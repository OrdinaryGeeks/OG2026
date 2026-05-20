using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OrdinaryGeeks.Shared.Identity;

namespace OrdinaryGeeks.Shared.Startup;

/// <summary>
/// Runs once on application start. Seeds the canonical Identity roles so that
/// [Authorize(Roles = "Admin")] checks have something to compare against on a
/// fresh database. Section-specific seeders can register additional IStartupTask
/// implementations and they'll all run from here in registration order.
/// </summary>
public class StartupTasksService : IHostedService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<StartupTasksService> _log;

    public StartupTasksService(IServiceProvider services, ILogger<StartupTasksService> log)
    {
        _services = services;
        _log = log;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
                _log.LogInformation("Seeded role {Role}", role);
            }
        }

        foreach (var task in scope.ServiceProvider.GetServices<IStartupTask>())
        {
            try { await task.RunAsync(cancellationToken); }
            catch (Exception ex) { _log.LogError(ex, "Startup task {Type} failed", task.GetType().Name); }
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

public interface IStartupTask
{
    Task RunAsync(CancellationToken ct);
}
