using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using OrdinaryGeeks.Shared.Identity;
using OrdinaryGeeks.TLife.Domain;

namespace OrdinaryGeeks.TLife.Services;

public static class IdentitySeeder
{
    public const string AdminRole = "Admin";
    public const string UserRole = "User";

    /// <summary>
    /// Idempotent: ensures the Admin/User roles exist and creates the admin
    /// account configured in <c>AdminUser:Email/Password</c> if missing.
    /// Safe to call on every app start.
    /// </summary>
    public static async Task SeedAsync(IServiceProvider services)
    {
        var roleMgr = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userMgr = services.GetRequiredService<UserManager<ApplicationUser>>();
        var config = services.GetRequiredService<IConfiguration>();
        var logger = services.GetRequiredService<ILoggerFactory>()
            .CreateLogger("IdentitySeeder");

        foreach (var role in new[] { AdminRole, UserRole })
        {
            if (!await roleMgr.RoleExistsAsync(role))
                await roleMgr.CreateAsync(new IdentityRole(role));
        }

        var adminEmail = config["AdminUser:Email"];
        var adminPwd = config["AdminUser:Password"];
        if (string.IsNullOrEmpty(adminEmail) || string.IsNullOrEmpty(adminPwd))
        {
            logger.LogWarning("AdminUser config missing; skipping admin seed.");
            return;
        }

        var existing = await userMgr.FindByEmailAsync(adminEmail);
        if (existing != null)
        {
            if (!await userMgr.IsInRoleAsync(existing, AdminRole))
                await userMgr.AddToRoleAsync(existing, AdminRole);
            return;
        }

        var admin = new ApplicationUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            EmailConfirmed = true,
            DisplayName = "Administrator",
        };
        var result = await userMgr.CreateAsync(admin, adminPwd);
        if (!result.Succeeded)
        {
            logger.LogError("Failed to create admin: {errors}",
                string.Join(", ", result.Errors.Select(e => e.Description)));
            return;
        }
        await userMgr.AddToRoleAsync(admin, AdminRole);
        logger.LogInformation("Seeded admin user {email}", adminEmail);
    }
}
