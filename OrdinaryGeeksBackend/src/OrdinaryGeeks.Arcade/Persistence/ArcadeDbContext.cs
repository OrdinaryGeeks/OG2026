using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using OrdinaryGeeks.Arcade.Domain.Common;
using OrdinaryGeeks.Arcade.Domain.Entities;

namespace OrdinaryGeeks.Arcade.Persistence;

/// <summary>
/// ArcadeForge bounded-context DbContext. Shares the underlying database with the
/// Identity AppDbContext (and other sections) but only owns the 'arcade' schema.
/// Identity tables are owned by AppDbContext in OrdinaryGeeks.Shared.
/// </summary>
public class ArcadeDbContext : DbContext
{
    public ArcadeDbContext(DbContextOptions<ArcadeDbContext> options) : base(options) { }

    public DbSet<Game> Games => Set<Game>();
    public DbSet<DataFile> DataFiles => Set<DataFile>();
    public DbSet<PlayerProfile> PlayerProfiles => Set<PlayerProfile>();
    public DbSet<PlayerGame> PlayerGames => Set<PlayerGame>();
    public DbSet<Save> Saves => Set<Save>();
    public DbSet<LeaderboardEntry> Leaderboards => Set<LeaderboardEntry>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<RoomMember> RoomMembers => Set<RoomMember>();
    public DbSet<MatchResult> MatchResults => Set<MatchResult>();
    public DbSet<MatchmakingQueueEntry> MatchmakingQueue => Set<MatchmakingQueueEntry>();
    public DbSet<Challenge> Challenges => Set<Challenge>();
    public DbSet<ChallengeProgress> ChallengeProgress => Set<ChallengeProgress>();
    public DbSet<Friendship> Friendships => Set<Friendship>();
    public DbSet<Guild> Guilds => Set<Guild>();
    public DbSet<GuildMember> GuildMembers => Set<GuildMember>();
    public DbSet<PartyGroup> PartyGroups => Set<PartyGroup>();
    public DbSet<PartyGroupMember> PartyGroupMembers => Set<PartyGroupMember>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<CampaignProgress> CampaignProgress => Set<CampaignProgress>();
    public DbSet<QuestProgress> QuestProgress => Set<QuestProgress>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AdminAction> AdminActions => Set<AdminAction>();
    public DbSet<TelemetryEvent> TelemetryEvents => Set<TelemetryEvent>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(ArcadeDbContext).Assembly);
    }

    public override int SaveChanges()
    {
        ApplyAuditAndSoftDelete();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyAuditAndSoftDelete();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void ApplyAuditAndSoftDelete()
    {
        var now = DateTime.UtcNow;
        foreach (EntityEntry entry in ChangeTracker.Entries())
        {
            if (entry.Entity is ITimestamped timestamped)
            {
                if (entry.State == EntityState.Added)
                {
                    if (timestamped.CreatedAt == default) timestamped.CreatedAt = now;
                    timestamped.UpdatedAt = now;
                }
                else if (entry.State == EntityState.Modified)
                {
                    timestamped.UpdatedAt = now;
                }
            }
            if (entry.State == EntityState.Deleted
                && entry.Entity is ISoftDeletable soft
                && entry.Entity is not IAlwaysHardDelete)
            {
                entry.State = EntityState.Modified;
                soft.IsDeleted = true;
                soft.DeletedAt = now;
            }
        }
    }
}
