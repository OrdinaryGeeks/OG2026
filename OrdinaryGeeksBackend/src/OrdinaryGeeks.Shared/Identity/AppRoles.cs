namespace OrdinaryGeeks.Shared.Identity;

public static class AppRoles
{
    public const string Admin = "Admin";
    public const string ArcadeAdmin = "ArcadeAdmin";
    public const string Vendor = "Vendor";
    public const string Client = "Client";
    public const string TLifeAdmin = "TLifeAdmin";
    public const string PriceProofModerator = "PriceProofModerator";

    public static readonly IReadOnlyList<string> All = new[]
    {
        Admin,
        ArcadeAdmin,
        Vendor,
        Client,
        TLifeAdmin,
        PriceProofModerator,
    };
}
