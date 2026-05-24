using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace OrdinaryGeeks.Shared.Media;

public static class MediaServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IObjectStorage"/> as a singleton backed by Cloudflare R2.
    /// Reads from configuration section "R2" (see <see cref="R2Options"/>).
    /// Idempotent — each per-app module can call this without conflict.
    /// </summary>
    public static IServiceCollection AddR2ObjectStorage(this IServiceCollection services, IConfiguration cfg)
    {
        var opt = cfg.GetSection("R2").Get<R2Options>() ?? new R2Options();
        services.TryAddSingleton(opt);
        services.TryAddSingleton<IObjectStorage>(sp => new R2ObjectStorage(sp.GetRequiredService<R2Options>()));
        return services;
    }
}
