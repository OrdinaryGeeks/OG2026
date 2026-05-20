using OrdinaryGeeks.Arcade.Domain.Common;

namespace OrdinaryGeeks.Arcade.Domain.Entities;

/// <summary>
/// Lightweight transient party. Distinct from Guild: short-lived, no roles.
/// </summary>
public class PartyGroup : ISoftDeletable, IConcurrent
{
    public Guid Id { get; set; }
    public string? Name { get; set; }
    public Guid OwnerId { get; set; }
    public PlayerProfile? Owner { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public ICollection<PartyGroupMember> Members { get; set; } = new List<PartyGroupMember>();
}

public class PartyGroupMember
{
    public Guid GroupId { get; set; }
    public PartyGroup? Group { get; set; }
    public Guid PlayerId { get; set; }
    public PlayerProfile? Player { get; set; }
    public DateTime JoinedAt { get; set; }
}
