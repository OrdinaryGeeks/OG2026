using System.ComponentModel.DataAnnotations;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace OrdinaryGeeks.Arcade.Dtos;

/// <summary>
/// Versioned envelope for an in-game save. Games supply their own
/// state shape inside <see cref="State"/>; the platform reads a small
/// set of well-known summary fields (<see cref="Player"/>,
/// <see cref="Progress"/>) so the save-slot list UI can show level /
/// chapter / playtime without parsing the blob.
///
/// <para><b>Versioning.</b> <see cref="SchemaVersion"/> is the snapshot
/// envelope version; <see cref="GameVersion"/> records the semver the
/// game shipped at and lets a game refuse to load older save formats.
/// Today we only accept <c>SchemaVersion == 1</c> — bumping requires a
/// backfill story for old saves so we keep it deliberate.</para>
///
/// <para><b>Opacity of State.</b> <see cref="State"/> is whatever the
/// game writes. The platform doesn't validate its shape and won't try
/// to migrate it. Games are expected to embed their own version marker
/// inside if they need to evolve.</para>
/// </summary>
public sealed record SaveSnapshot
{
    public const int CurrentSchemaVersion = 1;

    /// <summary>Envelope version. Today only 1 is accepted.</summary>
    [JsonPropertyName("schemaVersion")]
    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    /// <summary>Semver of the game build that produced this save (optional).</summary>
    [JsonPropertyName("gameVersion")]
    [MaxLength(32)]
    public string? GameVersion { get; init; }

    /// <summary>Identifier of the engine/SDK build that wrote the snapshot (optional).</summary>
    [JsonPropertyName("engineVersion")]
    [MaxLength(64)]
    public string? EngineVersion { get; init; }

    /// <summary>When the client captured the snapshot.</summary>
    [JsonPropertyName("capturedAt")]
    public DateTime CapturedAt { get; init; } = DateTime.UtcNow;

    /// <summary>Optional summary of the player at save time — drives the slot UI.</summary>
    [JsonPropertyName("player")]
    public SavePlayerSummary? Player { get; init; }

    /// <summary>Optional progress hint — used by the slot UI's "you're here" line.</summary>
    [JsonPropertyName("progress")]
    public SaveProgressSummary? Progress { get; init; }

    /// <summary>
    /// Game-specific state blob. Opaque to the platform — write what you
    /// want, but keep it within the size budget enforced by
    /// <c>SavesController.MaxSnapshotJsonChars</c>.
    /// </summary>
    [JsonPropertyName("state")]
    public JsonNode State { get; init; } = new JsonObject();
}

/// <summary>
/// Per-player summary surfaced in save listings. Every field is optional;
/// the slot UI renders what's available and skips the rest.
/// </summary>
public sealed record SavePlayerSummary
{
    /// <summary>Human-readable level / world / chapter identifier shown next to the slot.</summary>
    [JsonPropertyName("level")]
    [MaxLength(120)]
    public string? Level { get; init; }

    /// <summary>Player level (integer ladder). Distinct from <see cref="Level"/> by intent.</summary>
    [JsonPropertyName("rank")]
    public int? Rank { get; init; }

    /// <summary>Cumulative playtime in seconds.</summary>
    [JsonPropertyName("playTimeSeconds")]
    public long? PlayTimeSeconds { get; init; }

    /// <summary>Free-form 1-3 word location tag ("Inn at Riverbend", "Deep Caverns").</summary>
    [JsonPropertyName("locationLabel")]
    [MaxLength(120)]
    public string? LocationLabel { get; init; }
}

/// <summary>
/// Optional progress markers. None are required; games can populate
/// either or both as makes sense for the genre.
/// </summary>
public sealed record SaveProgressSummary
{
    /// <summary>Campaign envelope id the player is currently in.</summary>
    [JsonPropertyName("campaignId")]
    [MaxLength(128)]
    public string? CampaignId { get; init; }

    /// <summary>Chapter id within the campaign (matches CampaignProgress.ChapterId).</summary>
    [JsonPropertyName("chapterId")]
    [MaxLength(128)]
    public string? ChapterId { get; init; }

    /// <summary>Active quest envelope ids — short list, used to badge save slots.</summary>
    [JsonPropertyName("activeQuestIds")]
    public IReadOnlyList<string>? ActiveQuestIds { get; init; }
}
