using OrdinaryGeeks.PriceProof.Domain;

namespace OrdinaryGeeks.PriceProof.Reputation;

public interface IReputationService
{
    ReputationTier CalculateTier(UserReputation rep);
    decimal GetSubmissionWeight(int submitterReputation);
    bool CanSubmissionAffectAnalysis(int submitterReputation);
    UserReputation ApplySubmissionEvent(UserReputation rep);
    UserReputation ApplyAcceptanceEvent(UserReputation rep);
    UserReputation ApplyRejectionEvent(UserReputation rep);
    UserReputation ApplyUpheldReportEvent(UserReputation rep);
    UserReputation ApplyDismissedReportEvent(UserReputation rep);
}

public class ReputationService : IReputationService
{
    // Tier thresholds (Score-based; tunable)
    private const int TrustedThreshold  = 10;
    private const int VerifiedThreshold = 50;
    private const int ExpertThreshold   = 250;

    // Score deltas
    private const int SubmissionPoints       = 1;
    private const int AcceptedPoints         = 2;
    private const int RejectedPoints         = -10;
    private const int UpheldReportPoints     = 5;
    private const int DismissedReportPoints  = -2;

    // Minimum reputation before a submission counts toward statistical analysis.
    // New users can submit, but their data won't move the median until they
    // build a track record. This protects against drive-by spam.
    private const int MinReputationForAnalysisInfluence = 5;

    public ReputationTier CalculateTier(UserReputation rep) => rep.Score switch
    {
        >= ExpertThreshold   => ReputationTier.Expert,
        >= VerifiedThreshold => ReputationTier.Verified,
        >= TrustedThreshold  => ReputationTier.Trusted,
        _                    => ReputationTier.New
    };

    /// <summary>
    /// Returns a multiplier (0.0–1.0) for how much a submission counts in
    /// statistical analysis. New users contribute zero weight; experts full.
    /// </summary>
    public decimal GetSubmissionWeight(int submitterReputation)
    {
        if (submitterReputation < MinReputationForAnalysisInfluence) return 0m;
        if (submitterReputation >= ExpertThreshold)   return 1.0m;
        if (submitterReputation >= VerifiedThreshold) return 0.85m;
        if (submitterReputation >= TrustedThreshold)  return 0.65m;
        return 0.40m;
    }

    public bool CanSubmissionAffectAnalysis(int submitterReputation)
        => submitterReputation >= MinReputationForAnalysisInfluence;

    public UserReputation ApplySubmissionEvent(UserReputation rep)
    {
        rep.SubmissionCount++;
        rep.Score += SubmissionPoints;
        rep.Tier = CalculateTier(rep);
        rep.LastUpdatedAt = DateTime.UtcNow;
        return rep;
    }

    public UserReputation ApplyAcceptanceEvent(UserReputation rep)
    {
        rep.AcceptedCount++;
        rep.Score += AcceptedPoints;
        rep.Tier = CalculateTier(rep);
        rep.LastUpdatedAt = DateTime.UtcNow;
        return rep;
    }

    public UserReputation ApplyRejectionEvent(UserReputation rep)
    {
        rep.RejectedCount++;
        rep.Score += RejectedPoints;
        rep.Tier = CalculateTier(rep);
        rep.LastUpdatedAt = DateTime.UtcNow;
        return rep;
    }

    public UserReputation ApplyUpheldReportEvent(UserReputation rep)
    {
        rep.UpheldReportCount++;
        rep.Score += UpheldReportPoints;
        rep.Tier = CalculateTier(rep);
        rep.LastUpdatedAt = DateTime.UtcNow;
        return rep;
    }

    public UserReputation ApplyDismissedReportEvent(UserReputation rep)
    {
        rep.Score += DismissedReportPoints;
        rep.Tier = CalculateTier(rep);
        rep.LastUpdatedAt = DateTime.UtcNow;
        return rep;
    }
}
