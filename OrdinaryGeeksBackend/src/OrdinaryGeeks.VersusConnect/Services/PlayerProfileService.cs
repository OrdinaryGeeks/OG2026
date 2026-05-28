using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Shared.Identity;
using OrdinaryGeeks.VersusConnect.Domain;
using OrdinaryGeeks.VersusConnect.Persistence;

namespace OrdinaryGeeks.VersusConnect.Services;

/// <summary>
/// Centralises "give me this user's VersusConnect profile, creating one
/// if needed." Multiple controllers (Profile, Events, Signups, Friends)
/// need this — pulling it into a service avoids any controller having
/// to inject another controller.
/// </summary>
public class PlayerProfileService
{
    private readonly VersusConnectDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public PlayerProfileService(VersusConnectDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    public async Task<PlayerProfile> EnsureAsync(string userId, CancellationToken ct)
    {
        var profile = await _db.PlayerProfiles.FirstOrDefaultAsync(x => x.UserId == userId, ct);
        if (profile is not null) return profile;

        var user = await _users.FindByIdAsync(userId);
        var seed = user?.DisplayName ?? user?.UserName ?? "Player";
        profile = new PlayerProfile
        {
            UserId = userId,
            DisplayName = seed,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };
        _db.PlayerProfiles.Add(profile);
        await _db.SaveChangesAsync(ct);
        return profile;
    }
}
