using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.GroupNoteTake.Domain;

namespace OrdinaryGeeks.GroupNoteTake.Persistence;

/// <summary>
/// GroupNoteTake section DbContext. Extends <see cref="DbContext"/> (NOT
/// IdentityDbContext) per the architecture convention - Identity is owned
/// by <c>AppDbContext</c> in <c>OrdinaryGeeks.Shared</c>. All tables live
/// in the <c>groupnotetake</c> schema; migrations are tracked in
/// <c>__EFMigrationsHistory_GroupNoteTake</c> (set in
/// <c>GroupNoteTakeServiceCollectionExtensions</c>).
/// </summary>
public class GroupNoteTakeDbContext : DbContext
{
    public GroupNoteTakeDbContext(DbContextOptions<GroupNoteTakeDbContext> options) : base(options) { }

    public DbSet<StudyGroup>            Groups               => Set<StudyGroup>();
    public DbSet<StudyGroupMembership>  Memberships          => Set<StudyGroupMembership>();
    public DbSet<Note>                  Notes                => Set<Note>();
    public DbSet<Question>              Questions            => Set<Question>();
    public DbSet<QuestionReply>         QuestionReplies      => Set<QuestionReply>();
    public DbSet<QuizAlert>             QuizAlerts           => Set<QuizAlert>();
    public DbSet<AssignmentUpdate>      AssignmentUpdates    => Set<AssignmentUpdate>();
    public DbSet<DeviceRegistration>    DeviceRegistrations  => Set<DeviceRegistration>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.HasDefaultSchema("groupnotetake");

        mb.Entity<StudyGroup>(b =>
        {
            b.ToTable("Groups");
            b.HasKey(g => g.Id);
            b.Property(g => g.Name).IsRequired().HasMaxLength(120);
            b.Property(g => g.JoinCode).IsRequired().HasMaxLength(16);
            b.Property(g => g.CreatedByUserId).IsRequired().HasMaxLength(450);
            b.HasIndex(g => g.JoinCode).IsUnique();
            b.HasIndex(g => g.CreatedByUserId);
        });

        mb.Entity<StudyGroupMembership>(b =>
        {
            b.ToTable("Memberships");
            b.HasKey(m => m.Id);
            b.Property(m => m.UserId).IsRequired().HasMaxLength(450);
            b.Property(m => m.DisplayName).HasMaxLength(120);
            b.Property(m => m.Role).IsRequired().HasMaxLength(16);
            // Authorization lookup hot path: "is user X in group Y".
            b.HasIndex(m => new { m.GroupId, m.UserId }).IsUnique();
            b.HasIndex(m => m.UserId);
        });

        mb.Entity<Note>(b =>
        {
            b.ToTable("Notes");
            b.HasKey(n => n.Id);
            b.Property(n => n.AuthorId).IsRequired().HasMaxLength(450);
            b.Property(n => n.AuthorDisplayName).HasMaxLength(120);
            b.Property(n => n.ClassName).HasMaxLength(120);
            b.Property(n => n.Title).IsRequired().HasMaxLength(200);
            // Body is unbounded - nvarchar(max). Realistic notes are small
            // but a pasted lecture transcript should still fit.
            b.HasIndex(n => new { n.GroupId, n.CreatedAt });
            b.HasIndex(n => n.AuthorId);
        });

        mb.Entity<Question>(b =>
        {
            b.ToTable("Questions");
            b.HasKey(q => q.Id);
            b.Property(q => q.AuthorId).IsRequired().HasMaxLength(450);
            b.Property(q => q.AuthorDisplayName).HasMaxLength(120);
            b.Property(q => q.ClassName).HasMaxLength(120);
            b.HasIndex(q => new { q.GroupId, q.CreatedAt });
            b.HasIndex(q => q.AuthorId);
        });

        mb.Entity<QuestionReply>(b =>
        {
            b.ToTable("QuestionReplies");
            b.HasKey(r => r.Id);
            b.Property(r => r.AuthorId).IsRequired().HasMaxLength(450);
            b.Property(r => r.AuthorDisplayName).HasMaxLength(120);
            b.HasIndex(r => new { r.QuestionId, r.CreatedAt });
            b.HasIndex(r => r.AuthorId);
        });

        mb.Entity<QuizAlert>(b =>
        {
            b.ToTable("QuizAlerts");
            b.HasKey(a => a.Id);
            b.Property(a => a.AuthorId).IsRequired().HasMaxLength(450);
            b.Property(a => a.AuthorDisplayName).HasMaxLength(120);
            b.Property(a => a.ClassName).IsRequired().HasMaxLength(120);
            b.HasIndex(a => new { a.GroupId, a.CreatedAt });
            b.HasIndex(a => a.AuthorId);
        });

        mb.Entity<AssignmentUpdate>(b =>
        {
            b.ToTable("AssignmentUpdates");
            b.HasKey(u => u.Id);
            b.Property(u => u.AuthorId).IsRequired().HasMaxLength(450);
            b.Property(u => u.AuthorDisplayName).HasMaxLength(120);
            b.Property(u => u.ClassName).IsRequired().HasMaxLength(120);
            b.Property(u => u.AssignmentName).IsRequired().HasMaxLength(200);
            b.Property(u => u.ChangeType).IsRequired().HasMaxLength(32);
            b.HasIndex(u => new { u.GroupId, u.CreatedAt });
            b.HasIndex(u => u.AuthorId);
        });

        mb.Entity<DeviceRegistration>(b =>
        {
            b.ToTable("DeviceRegistrations");
            b.HasKey(d => d.Id);
            b.Property(d => d.UserId).IsRequired().HasMaxLength(450);
            b.Property(d => d.FcmToken).IsRequired().HasMaxLength(512);
            b.Property(d => d.Platform).HasMaxLength(16);
            // Tokens are globally unique to FCM so we make that a unique index;
            // a re-register on the same token is an upsert.
            b.HasIndex(d => d.FcmToken).IsUnique();
            b.HasIndex(d => d.UserId);
        });
    }
}
