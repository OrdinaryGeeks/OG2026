using OrdinaryGeeks.Arcade.Domain.Common;

namespace OrdinaryGeeks.Arcade.Domain.Entities;

public class Challenge : EntityBase
{
    public required string EnvelopeId { get; set; }
    public string? Name { get; set; }
    public required string ScopeGamesJson { get; set; }
    public required string DefinitionJson { get; set; }
    public DateTime? ExpiresAt { get; set; }
}

public class ChallengeProgress : IConcurrent
{
    public Guid PlayerId { get; set; }
    public PlayerProfile? Player { get; set; }
    public Guid ChallengeId { get; set; }
    public Challenge? Challenge { get; set; }
    public required string StepProgressJson { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
