namespace OrdinaryGeeks.Arcade.Domain.Common;

/// <summary>
/// Common fields on every business entity. Mirrors the SQL conventions:
/// GUID PK, created/updated timestamps, soft delete, ROWVERSION.
/// </summary>
public interface ISoftDeletable
{
    bool IsDeleted { get; set; }
    DateTime? DeletedAt { get; set; }
}

public interface ITimestamped
{
    DateTime CreatedAt { get; set; }
    DateTime UpdatedAt { get; set; }
}

public interface IConcurrent
{
    byte[] RowVersion { get; set; }
}

/// <summary>
/// Opt-out marker. Entities tagged with this are always hard-deleted, even
/// if they also implement <see cref="ISoftDeletable"/>. Use sparingly — soft
/// delete is the default for audit reasons. Today's only use case is
/// <c>Friendship</c>, where the composite PK (PlayerAId, PlayerBId) means a
/// soft-deleted row would block reuse of the same pair.
/// </summary>
public interface IAlwaysHardDelete { }

/// <summary>
/// Base class for entities that follow the standard pattern.
/// Identity is declared by the derived class (PK is always Id of type Guid).
/// </summary>
public abstract class EntityBase : ISoftDeletable, ITimestamped, IConcurrent
{
    public Guid Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
