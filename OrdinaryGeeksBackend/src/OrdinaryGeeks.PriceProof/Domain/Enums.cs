namespace OrdinaryGeeks.PriceProof.Domain;

public enum SourceType : byte
{
    Online = 1,
    Physical = 2
}

public enum PriceEntryStatus : byte
{
    Pending = 0,
    Active = 1,
    Hidden = 2,
    Rejected = 3
}

public enum ReputationTier : byte
{
    New = 0,
    Trusted = 1,
    Verified = 2,
    Expert = 3
}

public enum ReportStatus : byte
{
    Open = 0,
    Upheld = 1,
    Dismissed = 2
}

public enum ReportReason
{
    WrongPrice,
    WrongItem,
    Spam,
    Other
}
