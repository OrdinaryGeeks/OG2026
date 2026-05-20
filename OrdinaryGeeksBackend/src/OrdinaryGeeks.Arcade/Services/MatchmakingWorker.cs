using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrdinaryGeeks.Arcade.Domain.Entities;
using OrdinaryGeeks.Arcade.Options;
using OrdinaryGeeks.Arcade.Persistence;

namespace OrdinaryGeeks.Arcade.Services;

/// <summary>
/// Background worker that pairs queued players into <see cref="Room"/>s.
///
/// <para>Algorithm (expanding-band, mutual-tolerance):</para>
/// <list type="number">
///   <item>Expire entries past <c>ExpiresAt</c>; default <c>ExpiresAt</c> on
///   any open row that's missing one. Read all unmatched entries oldest-first.</item>
///   <item>Group by <c>(GameId, Mode)</c>. Within each group, walk entries
///   oldest-first because the oldest entry has both the longest wait <em>and</em>
///   the widest tolerance — matching them first maximises everyone's chance of
///   pairing on this tick.</item>
///   <item>For each candidate "leader," compute its current tolerance
///   <c>floor(secondsInQueue / ToleranceGrowthSeconds)</c>, capped at
///   <c>MaxBucketTolerance</c>. Find other entries within mutual tolerance —
///   both the leader's tolerance covers them <em>and</em> their tolerance covers
///   the leader. (Asymmetric matching would let a fresh entry get sucked into
///   a wide-band match it didn't sign up for.)</item>
///   <item>If at least <c>Game.MinPlayers</c> compatible entries exist, take up
///   to <c>Game.MaxPlayers</c> of them (the leader plus the oldest companions),
///   build a <see cref="Room"/>, seed <c>RoomMember</c> rows, stamp <c>RoomId</c>
///   on the queue entries. Otherwise the leader stays in queue for the next
///   tick — its tolerance grows another notch by then.</item>
/// </list>
///
/// <para>Unranked entries (<c>EloBucket == null</c>) skip the Elo check and
/// pair freely within their <c>(GameId, Mode)</c> group. Ranked entries only
/// match other ranked entries within tolerance; ranked and unranked never
/// mix even if the player base would otherwise be stranded.</para>
///
/// <para>Tick cadence: every <see cref="TickInterval"/>. Each tick is one
/// transaction. Per-tick exceptions are caught and logged so a bad input
/// doesn't stop the worker.</para>
/// </summary>
public sealed class MatchmakingWorker : BackgroundService
{
    public static readonly TimeSpan TickInterval = TimeSpan.FromSeconds(3);
    public static readonly TimeSpan EntryTtl = TimeSpan.FromMinutes(10);

    private readonly IServiceScopeFactory _scopes;
    private readonly IOptionsMonitor<MatchmakingOptions> _opts;
    private readonly ILogger<MatchmakingWorker> _log;

    public MatchmakingWorker(
        IServiceScopeFactory scopes,
        IOptionsMonitor<MatchmakingOptions> opts,
        ILogger<MatchmakingWorker> log)
    {
        _scopes = scopes;
        _opts = opts;
        _log = log;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await TickAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _log.LogError(ex, "MatchmakingWorker tick failed.");
            }

            try { await Task.Delay(TickInterval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task TickAsync(CancellationToken ct)
    {
        using var scope = _scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ArcadeDbContext>();
        var opts = _opts.CurrentValue;
        var now = DateTime.UtcNow;

        // Expire stale entries first — if a player queued, walked away, and
        // never cancelled, we don't want to match them indefinitely.
        var stale = await db.MatchmakingQueue
            .Where(q => q.RoomId == null && q.ExpiresAt != null && q.ExpiresAt < now)
            .ToListAsync(ct);
        if (stale.Count > 0)
        {
            db.MatchmakingQueue.RemoveRange(stale);
        }

        var entries = await db.MatchmakingQueue
            .Where(q => q.RoomId == null)
            .OrderBy(q => q.QueuedAt)
            .ToListAsync(ct);

        // Default an expiry on any open entry without one.
        foreach (var e in entries.Where(e => e.ExpiresAt == null))
            e.ExpiresAt = e.QueuedAt + EntryTtl;

        if (entries.Count == 0)
        {
            if (db.ChangeTracker.HasChanges()) await db.SaveChangesAsync(ct);
            return;
        }

        // Pull the games we touch this tick in one query.
        var gameIds = entries.Select(e => e.GameId).Distinct().ToList();
        var games = await db.Games.AsNoTracking()
            .Where(g => gameIds.Contains(g.Id))
            .ToDictionaryAsync(g => g.Id, ct);

        var roomsAdded = 0;

        // Group by (game, mode); inside each group, ranked vs unranked is a
        // hard partition (ranked never matches unranked). We process them
        // separately so the unranked-FIFO case stays simple and ranked can
        // do the expanding-band dance. Within each path, entries are
        // collapsed into atoms — a solo entry is one atom, a party
        // becomes one atom containing every member's entry. The matcher
        // treats an atom as indivisible: a party lands together or not.
        foreach (var modeGroup in entries.GroupBy(e => (e.GameId, e.Mode)))
        {
            if (!games.TryGetValue(modeGroup.Key.GameId, out var game)) continue;

            var modeIsMulti = !modeGroup.Key.Mode.Contains("single", StringComparison.OrdinalIgnoreCase);
            var min = modeIsMulti ? Math.Max(2, game.MinPlayers) : 1;
            var max = Math.Max(min, game.MaxPlayers);

            var unrankedAtoms = ToAtoms(modeGroup.Where(e => !e.EloBucket.HasValue));
            BuildRoomsFifo(db, game, modeGroup.Key.Mode, rankedMode: false,
                unrankedAtoms, min, max, ref roomsAdded);

            var rankedAtoms = ToAtoms(modeGroup.Where(e => e.EloBucket.HasValue));
            BuildRoomsRanked(db, game, modeGroup.Key.Mode, rankedAtoms,
                opts, now, min, max, ref roomsAdded);
        }

        if (db.ChangeTracker.HasChanges())
        {
            await db.SaveChangesAsync(ct);
            if (roomsAdded > 0)
                _log.LogDebug("Matchmaker tick: created {N} room(s).", roomsAdded);
        }
    }

    // ── Atom helpers ─────────────────────────────────────────────────────
    //
    // An "atom" is the smallest unit the matcher moves at once. Solos
    // contain exactly one entry; parties contain every member's entry.
    // The atom's OldestQueuedAt drives FIFO ordering and tolerance, and
    // EffectiveBucket is the rounded average of member buckets for the
    // ranked path (null for unranked).

    private sealed record QueueAtom(
        List<MatchmakingQueueEntry> Entries,
        int Size,
        DateTime OldestQueuedAt,
        int? EffectiveBucket);

    private static List<QueueAtom> ToAtoms(IEnumerable<MatchmakingQueueEntry> entries)
    {
        var partyBuckets = new Dictionary<Guid, List<MatchmakingQueueEntry>>();
        var atoms = new List<QueueAtom>();
        foreach (var e in entries)
        {
            if (e.PartyId is null)
            {
                atoms.Add(new QueueAtom([e], 1, e.QueuedAt, e.EloBucket));
                continue;
            }
            if (!partyBuckets.TryGetValue(e.PartyId.Value, out var list))
            {
                list = new List<MatchmakingQueueEntry>();
                partyBuckets[e.PartyId.Value] = list;
            }
            list.Add(e);
        }
        foreach (var (_, list) in partyBuckets)
        {
            var oldest = list.Min(x => x.QueuedAt);
            int? bucket = null;
            if (list.All(x => x.EloBucket.HasValue))
                bucket = (int)Math.Round(list.Average(x => (double)x.EloBucket!.Value));
            atoms.Add(new QueueAtom([..list], list.Count, oldest, bucket));
        }
        // Stable-sort: party atoms were collected out of order; final
        // ordering is strictly oldest-atom-first so leader selection is
        // deterministic across solos and parties.
        return atoms.OrderBy(a => a.OldestQueuedAt).ToList();
    }

    // ── Unranked: greedy atom packing into FIFO chunks ───────────────────

    private void BuildRoomsFifo(
        ArcadeDbContext db, Game game, string mode, bool rankedMode,
        List<QueueAtom> atoms, int min, int max, ref int roomsAdded)
    {
        if (atoms.Count == 0) return;
        var i = 0;
        while (i < atoms.Count)
        {
            if (atoms[i].Size > max)
            {
                // Oversize party can never fit this game. Skip the atom
                // so its members don't block the queue indefinitely; the
                // owner will see the entries TTL out eventually.
                i++;
                continue;
            }
            // Pack subsequent atoms up to max — parties stay whole.
            var chunk = new List<MatchmakingQueueEntry>();
            var j = i;
            while (j < atoms.Count && chunk.Count + atoms[j].Size <= max)
            {
                chunk.AddRange(atoms[j].Entries);
                j++;
            }
            if (chunk.Count < min)
            {
                // Not enough warm bodies starting from this atom — drop the
                // leader and retry from the next.
                i++;
                continue;
            }
            CreateRoom(db, game, mode, rankedMode, max, chunk, ref roomsAdded);
            i = j;
        }
    }

    // ── Ranked: expanding-band matching over atoms ───────────────────────

    private void BuildRoomsRanked(
        ArcadeDbContext db, Game game, string mode,
        List<QueueAtom> atoms,
        MatchmakingOptions opts, DateTime now,
        int min, int max, ref int roomsAdded)
    {
        if (atoms.Count == 0) return;

        var remaining = new LinkedList<QueueAtom>(atoms);
        while (remaining.Count > 0)
        {
            var leaderNode = remaining.First!;
            var leader = leaderNode.Value;

            if (leader.Size > max)
            {
                remaining.Remove(leaderNode);
                continue;
            }

            var leaderTolerance = ToleranceForAtom(leader, opts, now);

            // Companions: subsequent atoms within mutual tolerance whose
            // combined size still fits the leader's room budget. Parties
            // are taken whole or skipped — never split.
            var companions = new List<LinkedListNode<QueueAtom>>();
            var filled = leader.Size;
            var node = leaderNode.Next;
            while (node is not null && filled < max)
            {
                var cand = node.Value;
                if (cand.Size + filled <= max)
                {
                    var candTolerance = ToleranceForAtom(cand, opts, now);
                    if (CompatibleAtomsMutual(leader, cand, leaderTolerance, candTolerance))
                    {
                        companions.Add(node);
                        filled += cand.Size;
                    }
                }
                node = node.Next;
            }

            if (filled < min)
            {
                // Leader atom can't form a viable room this tick. Stays
                // in the DB, retried next tick with a wider tolerance.
                remaining.Remove(leaderNode);
                continue;
            }

            var chunk = new List<MatchmakingQueueEntry>(filled);
            chunk.AddRange(leader.Entries);
            foreach (var c in companions) chunk.AddRange(c.Value.Entries);

            CreateRoom(db, game, mode, rankedMode: true, max, chunk, ref roomsAdded);

            remaining.Remove(leaderNode);
            foreach (var c in companions) remaining.Remove(c);
        }
    }

    private static int ToleranceForAtom(QueueAtom a, MatchmakingOptions opts, DateTime now)
    {
        var seconds = (int)Math.Max(0, (now - a.OldestQueuedAt).TotalSeconds);
        var grown = opts.ToleranceGrowthSeconds <= 0 ? 0 : seconds / opts.ToleranceGrowthSeconds;
        return Math.Min(opts.MaxBucketTolerance, grown);
    }

    private static bool CompatibleAtomsMutual(QueueAtom a, QueueAtom b, int aTolerance, int bTolerance)
    {
        // Both atoms are on the ranked path → EffectiveBucket is populated.
        var diff = Math.Abs(a.EffectiveBucket!.Value - b.EffectiveBucket!.Value);
        return diff <= aTolerance && diff <= bTolerance;
    }

    private void CreateRoom(
        ArcadeDbContext db, Game game, string mode, bool rankedMode, int max,
        List<MatchmakingQueueEntry> chunk, ref int roomsAdded)
    {
        var room = new Room
        {
            GameId = game.Id,
            Mode = mode,
            HostPlayerId = chunk[0].PlayerId,
            MaxPlayers = max,
            IsRanked = rankedMode,
            State = "open",
        };
        db.Rooms.Add(room);
        roomsAdded += 1;

        foreach (var entry in chunk)
        {
            entry.RoomId = room.Id;
            // Seed the roster — leaderboard submit + chat game:{id} gate
            // both ask "was this player in this room?"; we're the authority.
            db.RoomMembers.Add(new RoomMember
            {
                RoomId = room.Id,
                PlayerId = entry.PlayerId,
            });
        }
        _log.LogInformation(
            "Matchmaker: paired {Count} players in game {GameSlug} mode {Mode} (ranked={Ranked}) into room {RoomId}.",
            chunk.Count, game.Slug, mode, rankedMode, room.Id);
    }
}
