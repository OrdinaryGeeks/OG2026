using OrdinaryGeeks.Arcade.Domain.Common;

namespace OrdinaryGeeks.Arcade.Domain.Entities;

/// <summary>
/// 1:1 with ASP.NET Identity's AspNetUsers (joined by UserId).
/// Holds gameplay-relevant fields; auth fields stay on the Identity user.
/// </summary>
public class PlayerProfile : EntityBase
{
    /// <summary>FK to AspNetUsers.Id (NVARCHAR(450) per Identity defaults).</summary>
    public required string UserId { get; set; }

    public required string DisplayName { get; set; }

    public bool IsAdmin { get; set; }

    public string? AvatarRef { get; set; }
    public string? Bio { get; set; }

    public ICollection<PlayerGame> PlayerGames { get; set; } = new List<PlayerGame>();
    public ICollection<Save> Saves { get; set; } = new List<Save>();
}
