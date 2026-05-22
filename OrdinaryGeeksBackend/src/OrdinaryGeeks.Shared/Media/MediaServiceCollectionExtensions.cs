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
        Console.WriteLine($"[R2 diag] AccountId='{opt.AccountId}' Bucket='{opt.Bucket}' AccessKeyId.Length={opt.AccessKeyId?.Length ?? 0} SecretAccessKey.Length={opt.SecretAccessKey?.Length ?? 0} Env={Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")}");
        services.TryAddSingleton(opt);
        services.TryAddSingleton<IObjectStorage>(sp => new R2ObjectStorage(sp.GetRequiredService<R2Options>()));
        return services;
    }
}
