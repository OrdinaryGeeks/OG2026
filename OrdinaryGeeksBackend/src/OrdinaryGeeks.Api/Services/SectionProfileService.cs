using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Arcade.Domain.Entities;
using OrdinaryGeeks.Arcade.Persistence;
using OrdinaryGeeks.Atelier.Persistence;
using OrdinaryGeeks.PriceProof.Domain;
using OrdinaryGeeks.PriceProof.Persistence;
using OrdinaryGeeks.Shared.Identity;
using OrdinaryGeeks.Shared.Persistence;

namespace OrdinaryGeeks.Api.Services;

/// <summary>
/// Builds the per-user "profiles" payload returned by /api/auth/login,
/// /api/auth/register, and /api/me. A user opts into a section via the
/// UserSections table; this service joins that opt-in against each
/// section's own profile data to produce the DTO the SPA expects.
///
/// Adding a new section means: extend KnownSections, add a Build method,
/// and append to BuildAsync's dictionary. The SectionTab on the frontend
/// then renders the JSON without any UI changes.
/// </summary>
public class SectionProfileService
{
    public static readonly IReadOnlyList<string> KnownSections =
        new[] { "arcade", "atelier", "tlife", "priceproof" };

    private readonly AppDbContext _app;
    private readonly ArcadeDbContext _arcade;
    private readonly AtelierDbContext _atelier;
    private readonly PriceProofDbContext _priceproof;

    public SectionProfileService(
        AppDbContext app,
        ArcadeDbContext arcade,
        AtelierDbContext atelier,
        PriceProofDbContext priceproof)
    {
        _app = app;
        _arcade = arcade;
        _atelier = atelier;
        _priceproof = priceproof;
    }

    public static bool IsValid(string section) => KnownSections.Contains(section);

    public async Task<Dictionary<string, object?>> BuildAsync(string userId, CancellationToken ct)
    {
        var enabled = await _app.UserSections
            .Where(x => x.UserId == userId)
            .Select(x => x.Section)
            .ToListAsync(ct);

        var result = new Dictionary<string, object?>();
        foreach (var section in enabled)
        {
            result[section] = section switch
            {
                "arcade" => await BuildArcadeAsync(userId, ct),
                "atelier" => await BuildAtelierAsync(userId, ct),
                "tlife" => BuildTLife(),
                "priceproof" => await BuildPriceProofAsync(userId, ct),
                _ => null,
            };
        }
        return result;
    }

    /// <summary>
    /// Idempotent. If the user is already opted into the section, returns
    /// the existing DTO. Otherwise inserts the UserSection row, creates the
    /// section-specific profile row when one is canonical (e.g. PlayerProfile
    /// for arcade), and returns the resulting DTO.
    /// </summary>
    public async Task<object?> EnableAsync(string userId, string displayName, string section, CancellationToken ct)
    {
        if (!IsValid(section))
            throw new ArgumentException($"Unknown section '{section}'.", nameof(section));

        var existing = await _app.UserSections
            .FirstOrDefaultAsync(x => x.UserId == userId && x.Section == section, ct);
        if (existing is null)
        {
            _app.UserSections.Add(new UserSection { UserId = userId, Section = section });
            await _app.SaveChangesAsync(ct);
        }

        // Some sections have a canonical profile row that callers expect to
        // exist as soon as the section is enabled (e.g. arcade can't render
        // without a PlayerProfile). Create them here so the first call after
        // enable returns a fully-populated DTO.
        return section switch
        {
            "arcade" => await EnsureArcadeAsync(userId, displayName, ct),
            "atelier" => await BuildAtelierAsync(userId, ct),
            "tlife" => BuildTLife(),
            "priceproof" => await EnsurePriceProofAsync(userId, ct),
            _ => null,
        };
    }

    private async Task<object> EnsureArcadeAsync(string userId, string displayName, CancellationToken ct)
    {
        var profile = await _arcade.PlayerProfiles.FirstOrDefaultAsync(x => x.UserId == userId, ct);
        if (profile is null)
        {
            profile = new PlayerProfile
            {
                UserId = userId,
                DisplayName = await PickUniqueDisplayNameAsync(displayName, ct),
            };
            _arcade.PlayerProfiles.Add(profile);
            await _arcade.SaveChangesAsync(ct);
        }
        return new { playerId = profile.Id, level = 0, isAdmin = profile.IsAdmin };
    }

    private async Task<string> PickUniqueDisplayNameAsync(string seed, CancellationToken ct)
    {
        var cleaned = string.IsNullOrWhiteSpace(seed) ? "Player" : seed.Trim();
        if (cleaned.Length > 60) cleaned = cleaned[..60];
        var candidate = cleaned;
        var suffix = 1;
        while (await _arcade.PlayerProfiles.AnyAsync(x => x.DisplayName == candidate, ct))
        {
            suffix++;
            candidate = $"{cleaned}{suffix}";
        }
        return candidate;
    }

    private async Task<object> BuildArcadeAsync(string userId, CancellationToken ct)
    {
        var profile = await _arcade.PlayerProfiles
            .Where(x => x.UserId == userId)
            .Select(x => new { x.Id, x.IsAdmin })
            .FirstOrDefaultAsync(ct);
        if (profile is null) return new { playerId = (Guid?)null, level = 0, isAdmin = false };
        return new { playerId = profile.Id, level = 0, isAdmin = profile.IsAdmin };
    }

    private async Task<object> BuildAtelierAsync(string userId, CancellationToken ct)
    {
        var vendor = await _atelier.Vendors
            .Where(x => x.OwnerId == userId)
            .Select(x => new { x.Id })
            .FirstOrDefaultAsync(ct);
        return vendor is null
            ? new { isVendor = false, vendorId = (Guid?)null }
            : new { isVendor = true, vendorId = (Guid?)vendor.Id };
    }

    private static object BuildTLife() => new { hasOnboarded = false };

    private async Task<object> EnsurePriceProofAsync(string userId, CancellationToken ct)
    {
        var rep = await _priceproof.UserReputations.FirstOrDefaultAsync(x => x.UserId == userId, ct);
        if (rep is null)
        {
            rep = new UserReputation
            {
                UserId = userId,
                Score = 0,
                Tier = ReputationTier.New,
                LastUpdatedAt = DateTime.UtcNow,
            };
            _priceproof.UserReputations.Add(rep);
            await _priceproof.SaveChangesAsync(ct);
        }
        return new { reputation = rep.Score, isModerator = rep.Tier >= ReputationTier.Verified };
    }

    private async Task<object> BuildPriceProofAsync(string userId, CancellationToken ct)
    {
        var rep = await _priceproof.UserReputations
            .Where(x => x.UserId == userId)
            .Select(x => new { x.Score, x.Tier })
            .FirstOrDefaultAsync(ct);
        return rep is null
            ? new { reputation = 0, isModerator = false }
            : new { reputation = rep.Score, isModerator = rep.Tier >= ReputationTier.Verified };
    }
}
