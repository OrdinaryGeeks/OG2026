using OrdinaryGeeks.Arcade.Domain.Common;

namespace OrdinaryGeeks.Arcade.Domain.Entities;

public class Game : EntityBase
{
    public required string Slug { get; set; }
    public required string DisplayName { get; set; }
    public string? Description { get; set; }

    /// <summary>
    /// CSV: 'singleplayer,multiplayer-coop'. Authoritative source is ManifestJson;
    /// this column is denormalized for indexable filter queries.
    /// </summary>
    public required string SupportedModes { get; set; }

    public bool HasCampaign { get; set; }
    public bool CampaignSupportsMultiplayer { get; set; }
    public int MinPlayers { get; set; } = 1;
    public int MaxPlayers { get; set; } = 1;

    /// <summary>
    /// Full GameManifest envelope payload as JSON.
    /// </summary>
    public string? ManifestJson { get; set; }

    public ICollection<DataFile> DataFiles { get; set; } = new List<DataFile>();
    public ICollection<PlayerGame> PlayerGames { get; set; } = new List<PlayerGame>();
}
