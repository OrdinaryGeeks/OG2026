using OrdinaryGeeks.Arcade.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace OrdinaryGeeks.Arcade.Persistence.Configurations;

public class LeaderboardConfig : IEntityTypeConfiguration<LeaderboardEntry>
{
    public void Configure(EntityTypeBuilder<LeaderboardEntry> b)
    {
        b.ToTable("Leaderboards", "arcade");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasDefaultValueSql("NEWSEQUENTIALID()");
        b.Property(x => x.LeaderboardKey).HasMaxLength(64).IsRequired();
        b.Property(x => x.MetadataJson).HasColumnType("nvarchar(max)");
        b.Property(x => x.SubmittedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.RowVersion).IsRowVersion();
        // Leaderboards table doesn't track CreatedAt/UpdatedAt; stub them out so EF doesn't try to write.
        b.Ignore(x => x.CreatedAt);
        b.Ignore(x => x.UpdatedAt);

        b.HasOne(x => x.Game).WithMany().HasForeignKey(x => x.GameId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Player).WithMany().HasForeignKey(x => x.PlayerId).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => new { x.GameId, x.LeaderboardKey, x.Score })
            .IsDescending(false, false, true)
            .HasFilter("[IsDeleted] = 0")
            .IncludeProperties(x => new { x.PlayerId, x.EloRating });

        b.HasQueryFilter(x => !x.IsDeleted);
    }
}

public class RoomConfig : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> b)
    {
        b.ToTable("Rooms", "arcade");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasDefaultValueSql("NEWSEQUENTIALID()");
        b.Property(x => x.Mode).HasMaxLength(32).IsRequired();
        b.Property(x => x.State).HasMaxLength(16).HasDefaultValue("open").IsRequired();
        b.Property(x => x.ServerEndpoint).HasMaxLength(256);
        b.Property(x => x.WorldStateJson).HasColumnType("nvarchar(max)");
        b.Property(x => x.RowVersion).IsRowVersion();
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        b.HasOne(x => x.Game).WithMany().HasForeignKey(x => x.GameId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.HostPlayer).WithMany().HasForeignKey(x => x.HostPlayerId).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => new { x.GameId, x.State }).HasFilter("[IsDeleted] = 0");

        b.HasQueryFilter(x => !x.IsDeleted);
    }
}

public class RoomMemberConfig : IEntityTypeConfiguration<RoomMember>
{
    public void Configure(EntityTypeBuilder<RoomMember> b)
    {
        b.ToTable("RoomMembers", "arcade");
        b.HasKey(x => new { x.RoomId, x.PlayerId });
        b.Property(x => x.JoinedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        b.HasOne(x => x.Room).WithMany().HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Player).WithMany().HasForeignKey(x => x.PlayerId).OnDelete(DeleteBehavior.Restrict);

        // "Was this player ever in this room?" is the hot query — the composite
        // PK already covers it. Add a per-player index for the reverse direction
        // ("what rooms have I been in?") plus a filtered active-membership index.
        b.HasIndex(x => x.PlayerId);
        b.HasIndex(x => new { x.RoomId, x.LeftAt }).HasFilter("[LeftAt] IS NULL");
    }
}

public class MatchResultConfig : IEntityTypeConfiguration<MatchResult>
{
    public void Configure(EntityTypeBuilder<MatchResult> b)
    {
        b.ToTable("MatchResults", "arcade");
        b.HasKey(x => new { x.RoomId, x.PlayerId });
        b.Property(x => x.SubmittedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        b.HasOne(x => x.Room).WithMany().HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Player).WithMany().HasForeignKey(x => x.PlayerId).OnDelete(DeleteBehavior.Restrict);

        // The EloWritebackWorker scans by RoomId; the PK leads with it so
        // the lookup is already cheap. Add a player-side index for the
        // (less-common) "show me my recent matches" query.
        b.HasIndex(x => x.PlayerId);
    }
}

public class MatchmakingQueueConfig : IEntityTypeConfiguration<MatchmakingQueueEntry>
{
    public void Configure(EntityTypeBuilder<MatchmakingQueueEntry> b)
    {
        b.ToTable("MatchmakingQueue", "arcade");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasDefaultValueSql("NEWSEQUENTIALID()");
        b.Property(x => x.Mode).HasMaxLength(32).IsRequired();
        b.Property(x => x.QueuedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        b.HasOne(x => x.Player).WithMany().HasForeignKey(x => x.PlayerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Game).WithMany().HasForeignKey(x => x.GameId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Room).WithMany().HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Party).WithMany().HasForeignKey(x => x.PartyId).OnDelete(DeleteBehavior.Restrict);

        // Filtered indexes: open queue scan + one-open-per-player guard.
        b.HasIndex(x => new { x.GameId, x.Mode, x.EloBucket, x.QueuedAt })
            .HasFilter("[RoomId] IS NULL");
        b.HasIndex(x => new { x.PlayerId, x.GameId, x.Mode })
            .IsUnique()
            .HasFilter("[RoomId] IS NULL");
        // The worker groups entries by PartyId to keep parties together —
        // a filtered index on the open rows makes that scan cheap.
        b.HasIndex(x => x.PartyId)
            .HasFilter("[RoomId] IS NULL AND [PartyId] IS NOT NULL");
    }
}

public class ChallengeConfig : IEntityTypeConfiguration<Challenge>
{
    public void Configure(EntityTypeBuilder<Challenge> b)
    {
        b.ToTable("Challenges", "arcade");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasDefaultValueSql("NEWSEQUENTIALID()");
        b.Property(x => x.EnvelopeId).HasMaxLength(128).IsRequired();
        b.Property(x => x.Name).HasMaxLength(256);
        b.Property(x => x.ScopeGamesJson).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.DefinitionJson).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.RowVersion).IsRowVersion();
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        b.HasIndex(x => x.EnvelopeId).IsUnique();
        b.HasQueryFilter(x => !x.IsDeleted);
    }
}

public class ChallengeProgressConfig : IEntityTypeConfiguration<ChallengeProgress>
{
    public void Configure(EntityTypeBuilder<ChallengeProgress> b)
    {
        b.ToTable("ChallengeProgress", "arcade");
        b.HasKey(x => new { x.PlayerId, x.ChallengeId });
        b.Property(x => x.StepProgressJson).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.RowVersion).IsRowVersion();

        b.HasOne(x => x.Player).WithMany().HasForeignKey(x => x.PlayerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Challenge).WithMany().HasForeignKey(x => x.ChallengeId).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => x.CompletedAt).HasFilter("[CompletedAt] IS NOT NULL");
    }
}

public class QuestProgressConfig : IEntityTypeConfiguration<QuestProgress>
{
    public void Configure(EntityTypeBuilder<QuestProgress> b)
    {
        b.ToTable("QuestProgress", "arcade");
        b.HasKey(x => x.Id);

        // Authoring identity: one quest progress row per (player, game, questId).
        // Room scoping is part of the unique key too — a coop room can have its
        // own progress row distinct from the player's singleplayer one.
        b.HasIndex(x => new { x.PlayerId, x.GameId, x.QuestId, x.RoomId })
         .IsUnique()
         .HasFilter("[RoomId] IS NULL")
         .HasDatabaseName("UX_QuestProgress_Player_Game_Quest_SingleplayerOnly");
        // For room-scoped progress we use a second non-unique index — the schema
        // accepts multiple per (player, game, questId) across rooms, so uniqueness
        // is only enforced for the singleplayer case where RoomId IS NULL.
        b.HasIndex(x => new { x.PlayerId, x.GameId, x.QuestId, x.RoomId })
         .HasFilter("[RoomId] IS NOT NULL")
         .HasDatabaseName("IX_QuestProgress_Player_Game_Quest_Room");

        b.Property(x => x.QuestId).HasMaxLength(128).IsRequired();
        b.Property(x => x.StepProgressJson).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.StartedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.RowVersion).IsRowVersion();

        b.HasOne(x => x.Player).WithMany().HasForeignKey(x => x.PlayerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Game).WithMany().HasForeignKey(x => x.GameId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Room).WithMany().HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.SetNull);

        b.HasIndex(x => x.CompletedAt).HasFilter("[CompletedAt] IS NOT NULL");
    }
}

public class FriendshipConfig : IEntityTypeConfiguration<Friendship>
{
    public void Configure(EntityTypeBuilder<Friendship> b)
    {
        b.ToTable("Friends", "arcade");
        b.HasKey(x => new { x.PlayerAId, x.PlayerBId });
        b.Property(x => x.Status).HasMaxLength(16).IsRequired();
        b.Property(x => x.RowVersion).IsRowVersion();
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        b.HasOne(x => x.PlayerA).WithMany().HasForeignKey(x => x.PlayerAId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.PlayerB).WithMany().HasForeignKey(x => x.PlayerBId).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => new { x.PlayerBId, x.Status }).HasFilter("[IsDeleted] = 0");
        b.HasQueryFilter(x => !x.IsDeleted);
    }
}

public class GuildConfig : IEntityTypeConfiguration<Guild>
{
    public void Configure(EntityTypeBuilder<Guild> b)
    {
        b.ToTable("Guilds", "arcade");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasDefaultValueSql("NEWSEQUENTIALID()");
        b.Property(x => x.Name).HasMaxLength(64).IsRequired();
        b.Property(x => x.Tag).HasMaxLength(8);
        b.Property(x => x.Description).HasMaxLength(1024);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        b.HasOne(x => x.Leader).WithMany().HasForeignKey(x => x.LeaderId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.Name)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        b.HasQueryFilter(x => !x.IsDeleted);
    }
}

public class GuildMemberConfig : IEntityTypeConfiguration<GuildMember>
{
    public void Configure(EntityTypeBuilder<GuildMember> b)
    {
        b.ToTable("GuildMembers", "arcade");
        b.HasKey(x => new { x.GuildId, x.PlayerId });
        b.Property(x => x.Role).HasMaxLength(16).HasDefaultValue("member").IsRequired();
        b.Property(x => x.JoinedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        b.HasOne(x => x.Guild).WithMany(g => g.Members).HasForeignKey(x => x.GuildId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Player).WithMany().HasForeignKey(x => x.PlayerId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.PlayerId);
    }
}

public class PartyGroupConfig : IEntityTypeConfiguration<PartyGroup>
{
    public void Configure(EntityTypeBuilder<PartyGroup> b)
    {
        b.ToTable("Groups", "arcade");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasDefaultValueSql("NEWSEQUENTIALID()");
        b.Property(x => x.Name).HasMaxLength(64);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        b.HasOne(x => x.Owner).WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Restrict);
        b.HasQueryFilter(x => !x.IsDeleted);
    }
}

public class PartyGroupMemberConfig : IEntityTypeConfiguration<PartyGroupMember>
{
    public void Configure(EntityTypeBuilder<PartyGroupMember> b)
    {
        b.ToTable("GroupMembers", "arcade");
        b.HasKey(x => new { x.GroupId, x.PlayerId });
        b.Property(x => x.JoinedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        b.HasOne(x => x.Group).WithMany(g => g.Members).HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Player).WithMany().HasForeignKey(x => x.PlayerId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.PlayerId);
    }
}

public class ChatMessageConfig : IEntityTypeConfiguration<ChatMessage>
{
    public void Configure(EntityTypeBuilder<ChatMessage> b)
    {
        b.ToTable("ChatMessages", "arcade");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasDefaultValueSql("NEWSEQUENTIALID()");
        b.Property(x => x.Channel).HasMaxLength(128).IsRequired();
        b.Property(x => x.Body).HasMaxLength(2000).IsRequired();
        b.Property(x => x.SentAt).HasDefaultValueSql("SYSUTCDATETIME()");

        b.HasOne(x => x.Sender).WithMany().HasForeignKey(x => x.SenderId).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => new { x.Channel, x.SentAt })
            .IsDescending(false, true)
            .HasFilter("[IsDeleted] = 0");

        b.HasQueryFilter(x => !x.IsDeleted);
    }
}

public class CampaignProgressConfig : IEntityTypeConfiguration<CampaignProgress>
{
    public void Configure(EntityTypeBuilder<CampaignProgress> b)
    {
        b.ToTable("CampaignProgress", "arcade");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasDefaultValueSql("NEWSEQUENTIALID()");
        b.Property(x => x.CampaignId).HasMaxLength(128).IsRequired();
        b.Property(x => x.ChapterId).HasMaxLength(128).IsRequired();
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        b.HasOne(x => x.Player).WithMany().HasForeignKey(x => x.PlayerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Game).WithMany().HasForeignKey(x => x.GameId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Room).WithMany().HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => new { x.PlayerId, x.GameId, x.CampaignId, x.ChapterId, x.RoomId }).IsUnique();
    }
}
