using OrdinaryGeeks.Arcade.Domain.Common;

namespace OrdinaryGeeks.Arcade.Domain.Entities;

public class Guild : EntityBase
{
    public required string Name { get; set; }
    public string? Tag { get; set; }
    public Guid LeaderId { get; set; }
    public PlayerProfile? Leader { get; set; }
    public string? Description { get; set; }

    public ICollection<GuildMember> Members { get; set; } = new List<GuildMember>();
}

public class GuildMember
{
    public Guid GuildId { get; set; }
    public Guild? Guild { get; set; }
    public Guid PlayerId { get; set; }
    public PlayerProfile? Player { get; set; }

    /// <summary>'leader' | 'officer' | 'member'.</summary>
    public string Role { get; set; } = "member";
    public DateTime JoinedAt { get; set; }
}
