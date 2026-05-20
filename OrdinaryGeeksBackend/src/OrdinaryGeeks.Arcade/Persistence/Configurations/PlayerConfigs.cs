using OrdinaryGeeks.Arcade.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace OrdinaryGeeks.Arcade.Persistence.Configurations;

public class PlayerProfileConfig : IEntityTypeConfiguration<PlayerProfile>
{
    public void Configure(EntityTypeBuilder<PlayerProfile> b)
    {
        b.ToTable("PlayerProfiles", "arcade");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasDefaultValueSql("NEWSEQUENTIALID()");
        b.Property(x => x.UserId).HasMaxLength(450).IsRequired();
        b.Property(x => x.DisplayName).HasMaxLength(64).IsRequired();
        b.Property(x => x.AvatarRef).HasMaxLength(256);
        b.Property(x => x.Bio).HasMaxLength(1024);
        b.Property(x => x.RowVersion).IsRowVersion();
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        b.HasIndex(x => x.UserId).IsUnique();
        b.HasIndex(x => x.DisplayName).IsUnique();
        b.HasIndex(x => x.IsAdmin)
            .HasFilter("[IsAdmin] = 1 AND [IsDeleted] = 0");

        b.HasQueryFilter(x => !x.IsDeleted);
    }
}

public class PlayerGameConfig : IEntityTypeConfiguration<PlayerGame>
{
    public void Configure(EntityTypeBuilder<PlayerGame> b)
    {
        b.ToTable("PlayerGames", "arcade");
        b.HasKey(x => new { x.PlayerId, x.GameId });
        b.Property(x => x.RowVersion).IsRowVersion();
        b.Property(x => x.Level).HasDefaultValue(1);
        b.Property(x => x.Xp).HasDefaultValue(0L);
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        b.HasOne(x => x.Player).WithMany(p => p.PlayerGames).HasForeignKey(x => x.PlayerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Game).WithMany(g => g.PlayerGames).HasForeignKey(x => x.GameId).OnDelete(DeleteBehavior.Restrict);

        b.HasQueryFilter(x => !x.IsDeleted);
    }
}

public class SaveConfig : IEntityTypeConfiguration<Save>
{
    public void Configure(EntityTypeBuilder<Save> b)
    {
        b.ToTable("Saves", "arcade");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasDefaultValueSql("NEWSEQUENTIALID()");
        b.Property(x => x.Label).HasMaxLength(128);
        b.Property(x => x.ScreenshotRef).HasMaxLength(256);
        b.Property(x => x.SnapshotJson).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.RowVersion).IsRowVersion();
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        b.HasOne(x => x.Player).WithMany(p => p.Saves).HasForeignKey(x => x.PlayerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Game).WithMany().HasForeignKey(x => x.GameId).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => new { x.PlayerId, x.GameId, x.SlotId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("UX_Saves_Player_Game_Slot");
        b.HasIndex(x => new { x.PlayerId, x.GameId })
            .HasFilter("[IsDeleted] = 0");

        b.HasQueryFilter(x => !x.IsDeleted);
    }
}

public class RefreshTokenConfig : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> b)
    {
        b.ToTable("RefreshTokens", "arcade");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasDefaultValueSql("NEWSEQUENTIALID()");

        // SHA-256 hex is 64 chars. Index for the lookup-on-refresh path.
        b.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
        b.HasIndex(x => x.TokenHash).IsUnique();

        b.HasIndex(x => x.PlayerId);

        b.Property(x => x.IssuedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        b.Property(x => x.ReplacedByHash).HasMaxLength(64);

        b.HasOne(x => x.Player)
            .WithMany()
            .HasForeignKey(x => x.PlayerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class AdminActionConfig : IEntityTypeConfiguration<AdminAction>
{
    public void Configure(EntityTypeBuilder<AdminAction> b)
    {
        b.ToTable("AdminActions", "arcade");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasDefaultValueSql("NEWSEQUENTIALID()");

        b.Property(x => x.ActorDisplayName).HasMaxLength(64).IsRequired();
        b.Property(x => x.TargetDisplayName).HasMaxLength(64).IsRequired();
        b.Property(x => x.Action).HasMaxLength(32).IsRequired();
        b.Property(x => x.Reason).HasMaxLength(1024);

        b.Property(x => x.At).HasDefaultValueSql("SYSUTCDATETIME()");

        // Indexed on At desc for recent-history listing,
        // and on TargetId for "everything that happened to player X".
        b.HasIndex(x => x.At).IsDescending();
        b.HasIndex(x => x.TargetId);

        // FKs without cascade: we want audit rows to survive even if the
        // referenced profile is somehow deleted. Display names are snapshotted
        // for that exact reason — the FK is just for navigability.
        b.HasOne(x => x.Actor).WithMany().HasForeignKey(x => x.ActorId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Target).WithMany().HasForeignKey(x => x.TargetId).OnDelete(DeleteBehavior.NoAction);
    }
}

public class TelemetryEventConfig : IEntityTypeConfiguration<TelemetryEvent>
{
    public void Configure(EntityTypeBuilder<TelemetryEvent> b)
    {
        b.ToTable("TelemetryEvents", "arcade");
        b.HasKey(x => x.Id);

        b.Property(x => x.Kind).HasMaxLength(64).IsRequired();
        // nvarchar(max) — payload shape varies by Kind and we don't want to
        // re-migrate every time a client adds a field.
        b.Property(x => x.PayloadJson).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.ReceivedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        // Queries are "what did player X do" and "how many of Kind Y in the
        // last hour" — both covered by these indexes.
        b.HasIndex(x => new { x.PlayerId, x.ReceivedAt }).IsDescending(false, true);
        b.HasIndex(x => new { x.Kind, x.ReceivedAt }).IsDescending(false, true);

        b.HasOne(x => x.Player).WithMany().HasForeignKey(x => x.PlayerId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
