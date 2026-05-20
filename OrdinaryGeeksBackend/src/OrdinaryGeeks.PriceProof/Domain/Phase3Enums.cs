namespace OrdinaryGeeks.PriceProof.Domain;

public enum DevicePlatform : byte
{
    Ios = 1,
    Android = 2,
    Web = 3
}

public enum NotificationEventType
{
    RealLow,
    GenuineDeal,
    FakeSale,
    TargetHit,
    Digest
}

public enum ScrapeStatus
{
    Ok,
    Blocked,
    ParseFailed,
    Disabled,
    Removed,
    NetworkError
}

public enum ParserStrategy
{
    JsonLd,           // schema.org Product offers
    OpenGraph,        // og:price:amount
    Microdata,        // itemprop="price"
    CssSelector,      // user-provided CSS path
    Heuristic         // best-effort regex fallback
}
