using OrdinaryGeeks.Arcade.Dtos;
using OrdinaryGeeks.Arcade.Services;
using OrdinaryGeeks.Arcade.Helpers;
using OrdinaryGeeks.Arcade.Domain.Entities;
using OrdinaryGeeks.Arcade.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace OrdinaryGeeks.Api.Controllers.Arcade;

/// <summary>
/// Guilds. Mirrors rest-api.md §12.
///
/// Role hierarchy: leader &gt; officer &gt; member.
///   * Leader: exactly one per guild, owns the guild's destruction, can
///     promote/demote/kick anyone, can transfer leadership by promoting an
///     officer-then-leaving (auto-transfer on leader leave is also implemented).
///   * Officer: can kick members; cannot kick officers or the leader; cannot
///     promote or demote anyone (leader-only).
///   * Member: read-only.
///
/// Guilds in v1 are publicly joinable: anyone signed in can call /join.
/// Invite-only and application-based guilds are deliberately deferred.
/// </summary>
[ApiController]
[Route("api/arcade/v1/guilds")]
[Authorize]
public class GuildsController : ControllerBase
{
    private const string RoleLeader = "leader";
    private const string RoleOfficer = "officer";
    private const string RoleMember = "member";

    private readonly ArcadeDbContext _db;
    private readonly SocialEventDispatcher _events;

    public GuildsController(ArcadeDbContext db, SocialEventDispatcher events)
    {
        _db = db;
        _events = events;
    }

    // -----------------------------------------------------------------------
    // Public reads
    // -----------------------------------------------------------------------

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<GuildSummary>>> List([FromQuery] string? q, CancellationToken ct)
    {
        var query = _db.Guilds.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(g => EF.Functions.Like(g.Name, $"%{q}%"));

        var rows = await query
            .OrderBy(g => g.Name)
            .Take(200)
            .Select(g => new
            {
                g.Id, g.Name, g.Tag, g.CreatedAt,
                MemberCount = g.Members.Count
            })
            .ToListAsync(ct);

        return Ok(rows.Select(r => new GuildSummary(r.Id, r.Name, r.Tag, r.MemberCount, r.CreatedAt)));
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<GuildDetail>> Get(Guid id, CancellationToken ct)
    {
        var guild = await _db.Guilds.AsNoTracking()
            .FirstOrDefaultAsync(g => g.Id == id, ct);
        if (guild is null) return Problems.NotFound("Guild");

        var members = await _db.GuildMembers.AsNoTracking()
            .Where(m => m.GuildId == id)
            .Join(_db.PlayerProfiles.AsNoTracking(),
                m => m.PlayerId,
                p => p.Id,
                (m, p) => new GuildMemberDto(p.Id, p.DisplayName, m.Role, m.JoinedAt))
            .OrderBy(m => m.Role == RoleLeader ? 0 : m.Role == RoleOfficer ? 1 : 2)
            .ThenBy(m => m.JoinedAt)
            .ToListAsync(ct);

        return Ok(new GuildDetail(
            guild.Id, guild.Name, guild.Tag, guild.Description,
            guild.LeaderId, guild.CreatedAt, members));
    }

    // -----------------------------------------------------------------------
    // Writes
    // -----------------------------------------------------------------------

    [HttpPost]
    public async Task<ActionResult<GuildDetail>> Create([FromBody] GuildCreateRequest body, CancellationToken ct)
    {
        Guid me = User.GetPlayerId() ?? Guid.Empty;
        if (me == Guid.Empty) return Problems.Unauthorized();

        if (string.IsNullOrWhiteSpace(body.Name))
            return Problems.Validation("name", "Required.");
        if (body.Name.Length is < 3 or > 64)
            return Problems.Validation("name", "Must be 3..64 characters.");
        if (body.Tag is { Length: > 8 })
            return Problems.Validation("tag", "Tag is at most 8 characters.");
        if (body.Description is { Length: > 1024 })
            return Problems.Validation("description", "Description is at most 1024 characters.");

        if (await _db.Guilds.AnyAsync(g => g.Name == body.Name, ct))
            return Problems.Conflict("Guild name already taken.");

        var guild = new Guild
        {
            Name = body.Name.Trim(),
            Tag = string.IsNullOrWhiteSpace(body.Tag) ? null : body.Tag.Trim(),
            Description = string.IsNullOrWhiteSpace(body.Description) ? null : body.Description.Trim(),
            LeaderId = me
        };
        _db.Guilds.Add(guild);

        // Author is automatically the leader and the first member.
        _db.GuildMembers.Add(new GuildMember
        {
            Guild = guild,
            PlayerId = me,
            Role = RoleLeader,
            JoinedAt = DateTime.UtcNow
        });

        try { await _db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { return Problems.Conflict("Guild name already taken."); }

        // No fan-out — there's nobody to fan out to yet.
        var detail = new GuildDetail(
            guild.Id, guild.Name, guild.Tag, guild.Description,
            guild.LeaderId, guild.CreatedAt,
            new List<GuildMemberDto> { new(me, "you", RoleLeader, DateTime.UtcNow) });
        return CreatedAtAction(nameof(Get), new { id = guild.Id }, detail);
    }

    [HttpPost("{id:guid}/join")]
    public async Task<IActionResult> Join(Guid id, CancellationToken ct)
    {
        Guid me = User.GetPlayerId() ?? Guid.Empty;
        if (me == Guid.Empty) return Problems.Unauthorized();

        var guild = await _db.Guilds.FirstOrDefaultAsync(g => g.Id == id, ct);
        if (guild is null) return Problems.NotFound("Guild");

        bool already = await _db.GuildMembers.AnyAsync(m => m.GuildId == id && m.PlayerId == me, ct);
        if (already) return Problems.Conflict("Already a member.");

        _db.GuildMembers.Add(new GuildMember
        {
            GuildId = id,
            PlayerId = me,
            Role = RoleMember,
            JoinedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync(ct);

        // Fan out to existing members (this won't reach the joiner — they're not
        // subscribed to the guild's chat group yet; their REST response is the
        // notification for them). See SocialEventDispatcher's TODO note.
        await _events.ToGuildAsync(id, "guild.joined", actorId: me, subjectId: me, payload: null!);
        return NoContent();
    }

    [HttpPost("{id:guid}/leave")]
    public async Task<IActionResult> Leave(Guid id, CancellationToken ct)
    {
        Guid me = User.GetPlayerId() ?? Guid.Empty;
        if (me == Guid.Empty) return Problems.Unauthorized();

        var guild = await _db.Guilds.FirstOrDefaultAsync(g => g.Id == id, ct);
        if (guild is null) return Problems.NotFound("Guild");

        var membership = await _db.GuildMembers.FirstOrDefaultAsync(m => m.GuildId == id && m.PlayerId == me, ct);
        if (membership is null) return Problems.NotFound("Membership");

        bool isLeader = guild.LeaderId == me;
        _db.GuildMembers.Remove(membership);

        if (isLeader)
        {
            // Auto-transfer or disband. Find the longest-serving officer; if none,
            // longest-serving member; if no other members, disband the guild.
            var heir = await _db.GuildMembers.AsNoTracking()
                .Where(m => m.GuildId == id && m.PlayerId != me)
                .OrderBy(m => m.Role == RoleOfficer ? 0 : 1)
                .ThenBy(m => m.JoinedAt)
                .FirstOrDefaultAsync(ct);

            if (heir is null)
            {
                _db.Guilds.Remove(guild); // soft-delete via overridden SaveChanges
                await _db.SaveChangesAsync(ct);
                await _events.ToGuildAsync(id, "guild.disbanded", actorId: me, subjectId: null, payload: null!);
                return NoContent();
            }

            // Promote heir, save, fan out two events.
            var heirRow = await _db.GuildMembers.FirstAsync(m => m.GuildId == id && m.PlayerId == heir.PlayerId, ct);
            heirRow.Role = RoleLeader;
            guild.LeaderId = heir.PlayerId;
            await _db.SaveChangesAsync(ct);

            await _events.ToGuildAsync(id, "guild.promoted", actorId: me, subjectId: heir.PlayerId,
                payload: new { newRole = RoleLeader, reason = "leader-left" });
            await _events.ToPlayerAsync(me, "guild.kicked", actorId: me, subjectId: me,
                payload: new { reason = "self-leave" });
            return NoContent();
        }

        await _db.SaveChangesAsync(ct);
        await _events.ToGuildAsync(id, "guild.kicked", actorId: me, subjectId: me, payload: new { reason = "self-leave" });
        return NoContent();
    }

    [HttpPost("{id:guid}/members/{playerId:guid}/promote")]
    public Task<IActionResult> Promote(Guid id, Guid playerId, CancellationToken ct) =>
        ChangeRole(id, playerId, RoleOfficer, "guild.promoted", leaderOnly: true, ct);

    [HttpPost("{id:guid}/members/{playerId:guid}/demote")]
    public Task<IActionResult> Demote(Guid id, Guid playerId, CancellationToken ct) =>
        ChangeRole(id, playerId, RoleMember, "guild.demoted", leaderOnly: true, ct);

    [HttpPost("{id:guid}/members/{playerId:guid}/kick")]
    public async Task<IActionResult> Kick(Guid id, Guid playerId, CancellationToken ct)
    {
        Guid me = User.GetPlayerId() ?? Guid.Empty;
        if (me == Guid.Empty) return Problems.Unauthorized();
        if (playerId == me) return Problems.Validation("playerId", "Use leave to remove yourself.");

        var guild = await _db.Guilds.FirstOrDefaultAsync(g => g.Id == id, ct);
        if (guild is null) return Problems.NotFound("Guild");

        var (callerRole, targetRow) = await LoadCallerAndTarget(id, me, playerId, ct);
        if (callerRole is null) return Problems.Forbidden("Not a member of this guild.");
        if (targetRow is null) return Problems.NotFound("Member");

        // Authorization: leader can kick anyone (except themselves).
        // Officer can kick members but not other officers or the leader.
        bool callerIsLeader = guild.LeaderId == me;
        bool callerIsOfficer = callerRole == RoleOfficer;
        bool targetIsLeader = targetRow.PlayerId == guild.LeaderId;

        if (targetIsLeader)
            return Problems.Forbidden("The leader cannot be kicked. Transfer leadership first.");
        if (!callerIsLeader)
        {
            if (!callerIsOfficer) return Problems.Forbidden("Only officers and the leader can kick.");
            if (targetRow.Role == RoleOfficer) return Problems.Forbidden("Officers cannot kick other officers.");
        }

        _db.GuildMembers.Remove(targetRow);
        await _db.SaveChangesAsync(ct);

        await _events.ToGuildAsync(id, "guild.kicked", actorId: me, subjectId: playerId, payload: new { reason = "kicked" });
        await _events.ToPlayerAsync(playerId, "guild.kicked", actorId: me, subjectId: playerId, payload: new { reason = "kicked" });
        return NoContent();
    }

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    private async Task<IActionResult> ChangeRole(Guid id, Guid playerId, string newRole, string evtKind, bool leaderOnly, CancellationToken ct)
    {
        Guid me = User.GetPlayerId() ?? Guid.Empty;
        if (me == Guid.Empty) return Problems.Unauthorized();

        var guild = await _db.Guilds.FirstOrDefaultAsync(g => g.Id == id, ct);
        if (guild is null) return Problems.NotFound("Guild");

        if (leaderOnly && guild.LeaderId != me)
            return Problems.Forbidden("Only the leader can change roles.");

        if (playerId == guild.LeaderId)
            return Problems.Validation("playerId", "Cannot change the leader's role through this endpoint.");

        var target = await _db.GuildMembers.FirstOrDefaultAsync(m => m.GuildId == id && m.PlayerId == playerId, ct);
        if (target is null) return Problems.NotFound("Member");
        if (target.Role == newRole) return Problems.Conflict($"Already {newRole}.");

        target.Role = newRole;
        await _db.SaveChangesAsync(ct);

        await _events.ToGuildAsync(id, evtKind, actorId: me, subjectId: playerId, payload: new { newRole });
        await _events.ToPlayerAsync(playerId, evtKind, actorId: me, subjectId: playerId, payload: new { newRole });
        return NoContent();
    }

    private async Task<(string? callerRole, GuildMember? target)> LoadCallerAndTarget(
        Guid guildId, Guid me, Guid otherPlayerId, CancellationToken ct)
    {
        // One round-trip for both rows.
        var rows = await _db.GuildMembers.AsNoTracking()
            .Where(m => m.GuildId == guildId && (m.PlayerId == me || m.PlayerId == otherPlayerId))
            .ToListAsync(ct);

        string? callerRole = rows.FirstOrDefault(r => r.PlayerId == me)?.Role;
        // We need the tracked target row for mutation.
        GuildMember? target = null;
        if (rows.Any(r => r.PlayerId == otherPlayerId))
            target = await _db.GuildMembers.FirstOrDefaultAsync(m => m.GuildId == guildId && m.PlayerId == otherPlayerId, ct);
        return (callerRole, target);
    }
}
