using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdinaryGeeks.Arcade.Domain.Entities;
using OrdinaryGeeks.Arcade.Dtos;
using OrdinaryGeeks.Arcade.Persistence;
using OrdinaryGeeks.Arcade.Services.Validation;

namespace OrdinaryGeeks.Arcade.Helpers;

public static class ClaimsExtensions
{
    public static Guid? GetPlayerId(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue("playerId");
        return Guid.TryParse(raw, out var g) ? g : null;
    }

    public static bool IsAdmin(this ClaimsPrincipal user) => user.IsInRole("admin");
}

public static class Problems
{
    public static ObjectResult Validation(IEnumerable<ValidationFailure> failures)
        => new(new ProblemBody(new ProblemError(
            "validation_failed",
            "Validation failed.",
            failures.Select(f => new ProblemDetailEntry(f.Path, f.Message)).ToList())))
        { StatusCode = 400 };

    public static ObjectResult Validation(string path, string message)
        => new(new ProblemBody(new ProblemError(
            "validation_failed",
            "Validation failed.",
            [new ProblemDetailEntry(path, message)])))
        { StatusCode = 400 };

    public static ObjectResult NotFound(string what)
        => new(new ProblemBody(new ProblemError("not_found", $"{what} not found."))) { StatusCode = 404 };

    public static ObjectResult Conflict(string message)
        => new(new ProblemBody(new ProblemError("conflict", message))) { StatusCode = 409 };

    public static ObjectResult Forbidden(string message = "Forbidden.")
        => new(new ProblemBody(new ProblemError("forbidden", message))) { StatusCode = 403 };

    public static ObjectResult Unauthorized(string message = "Unauthorized.")
        => new(new ProblemBody(new ProblemError("unauthorized", message))) { StatusCode = 401 };
}

public static class AdminGuard
{
    public static async Task<(PlayerProfile? Profile, ObjectResult? Error)> RequireAdminAsync(
        this ControllerBase ctrl,
        ArcadeDbContext db,
        CancellationToken ct)
    {
        var playerId = ctrl.User.GetPlayerId();
        if (playerId is null)
            return (null, Problems.Unauthorized());
        var profile = await db.PlayerProfiles.FirstOrDefaultAsync(p => p.Id == playerId, ct);
        if (profile is null)
            return (null, Problems.Unauthorized("Profile not found for caller."));
        if (!profile.IsAdmin)
            return (null, Problems.Forbidden("Admin privileges required."));
        return (profile, null);
    }
}
