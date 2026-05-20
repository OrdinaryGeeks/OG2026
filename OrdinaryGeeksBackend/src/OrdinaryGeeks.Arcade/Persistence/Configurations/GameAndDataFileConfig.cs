using OrdinaryGeeks.Arcade.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace OrdinaryGeeks.Arcade.Persistence.Configurations;

public class GameConfig : IEntityTypeConfiguration<Game>
{
    public void Configure(EntityTypeBuilder<Game> b)
    {
        b.ToTable("Games", "arcade");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasDefaultValueSql("NEWSEQUENTIALID()");
        b.Property(x => x.Slug).HasMaxLength(64).IsRequired();
        b.Property(x => x.DisplayName).HasMaxLength(128).IsRequired();
        b.Property(x => x.Description).HasMaxLength(1024);
        b.Property(x => x.SupportedModes).HasMaxLength(128).IsRequired();
        b.Property(x => x.ManifestJson).HasColumnType("nvarchar(max)");
        b.Property(x => x.RowVersion).IsRowVersion();
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.HasIndex(x => x.Slug).IsUnique();
        b.HasQueryFilter(x => !x.IsDeleted);
    }
}

public class DataFileConfig : IEntityTypeConfiguration<DataFile>
{
    public void Configure(EntityTypeBuilder<DataFile> b)
    {
        b.ToTable("DataFiles", "arcade");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasDefaultValueSql("NEWSEQUENTIALID()");
        b.Property(x => x.Kind).HasMaxLength(64).IsRequired();
        b.Property(x => x.EnvelopeId).HasMaxLength(128).IsRequired();
        b.Property(x => x.Name).HasMaxLength(256);
        b.Property(x => x.PayloadJson).HasColumnType("nvarchar(max)").IsRequired();
        b.Property(x => x.TagsJson).HasColumnType("nvarchar(max)");

        // SchemaVersion is a computed column produced by SQL.
        b.Property(x => x.SchemaVersion)
            .HasComputedColumnSql("JSON_VALUE([PayloadJson], '$.\"$schema\"')", stored: true)
            .ValueGeneratedOnAddOrUpdate()
            .HasMaxLength(64);

        b.Property(x => x.RowVersion).IsRowVersion();
        b.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        b.HasOne(x => x.Game)
            .WithMany(g => g.DataFiles)
            .HasForeignKey(x => x.GameId)
            .OnDelete(DeleteBehavior.Restrict);

        // Two filtered unique indexes mirror the SQL: one for game-scoped envelopes,
        // one for cross-game (where GameId IS NULL).
        b.HasIndex(x => new { x.GameId, x.Kind, x.EnvelopeId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0 AND [GameId] IS NOT NULL")
            .HasDatabaseName("UX_DataFiles_Game_Kind_EnvelopeId");

        b.HasIndex(x => new { x.Kind, x.EnvelopeId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0 AND [GameId] IS NULL")
            .HasDatabaseName("UX_DataFiles_Global_Kind_EnvelopeId");

        b.HasIndex(x => new { x.Kind, x.GameId })
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("IX_DataFiles_Kind_Game");

        b.HasQueryFilter(x => !x.IsDeleted);
    }
}
