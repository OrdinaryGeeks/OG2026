using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrdinaryGeeks.PriceProof.BackgroundJobs;
using OrdinaryGeeks.PriceProof.Detection;
using OrdinaryGeeks.PriceProof.Notifications;
using OrdinaryGeeks.PriceProof.Persistence;
using OrdinaryGeeks.PriceProof.Photos;
using OrdinaryGeeks.PriceProof.Reputation;
using OrdinaryGeeks.PriceProof.Services;
using OrdinaryGeeks.Shared.Identity;
using OrdinaryGeeks.Shared.Media;
using OrdinaryGeeks.PriceProof.Scraping;
using OrdinaryGeeks.PriceProof.Scraping.Parsers;

namespace OrdinaryGeeks.PriceProof.Startup;

public static class PriceProofServiceCollectionExtensions
{
    public static IServiceCollection AddPriceProofModule(this IServiceCollection services, IConfiguration cfg)
    {
        services.AddDbContext<PriceProofDbContext>(o =>
            o.UseSqlServer(cfg.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_PriceProof")));

        services.AddSingleton<IReputationService, ReputationService>();
        services.AddSingleton(new DetectorOptions());
        services.AddSingleton<FakeSaleDetector>();

        // Legacy multipart photo flow stays on Azure Blob for backward compatibility
        // with the existing PriceEntriesController.UploadPhoto endpoint. New code
        // (Wardrobe/Transform/PriceProof presigned URLs) goes through R2 via the
        // shared IObjectStorage abstraction.
        var blobConn = cfg["PriceProof:BlobStorage:ConnectionString"] ?? "UseDevelopmentStorage=true";
        var blobContainer = cfg["PriceProof:BlobStorage:ContainerName"] ?? "priceproof-photos";
        services.AddSingleton<IPhotoStorage>(_ => new AzureBlobPhotoStorage(blobConn, blobContainer));

        // Shared R2 storage — idempotent registration, safe across modules.
        services.AddR2ObjectStorage(cfg);

        services.AddHttpClient();
        var pushMode = cfg["PriceProof:Push:Mode"] ?? "Logging";
        if (string.Equals(pushMode, "Fcm", StringComparison.OrdinalIgnoreCase))
        {
            var fcm = cfg.GetSection("PriceProof:Push:Fcm").Get<FcmSettings>() ?? new FcmSettings();
            services.AddSingleton(fcm);
            services.AddSingleton<IFcmTokenProvider, GoogleServiceAccountTokenProvider>();
            services.AddSingleton<IPushSender, FcmPushSender>();
        }
        else
        {
            services.AddSingleton<IPushSender, LoggingPushSender>();
        }

        services.AddSingleton<IPriceParser, JsonLdPriceParser>();
        services.AddSingleton<IPriceParser, OpenGraphPriceParser>();
        services.AddSingleton<IPriceParser, MicrodataPriceParser>();
        services.AddSingleton<ParserRegistry>();

        services.AddSingleton(cfg.GetSection("PriceProof:Analysis").Get<AnalysisRefreshOptions>() ?? new AnalysisRefreshOptions());
        services.AddHostedService<AnalysisRefreshService>();

        services.AddSingleton(cfg.GetSection("PriceProof:Sitemap").Get<SitemapOptions>() ?? new SitemapOptions());
        services.AddHostedService<SitemapBuilder>();

        services.AddSingleton(cfg.GetSection("PriceProof:WatchAlerts").Get<WatchAlertOptions>() ?? new WatchAlertOptions());
        services.AddHostedService<WatchAlertService>();

        services.AddSingleton(cfg.GetSection("PriceProof:Scraping").Get<ScrapeOptions>() ?? new ScrapeOptions());
        services.AddHostedService<ScrapeWorkerService>();

        services.AddScoped<IUserDataPurger, PriceProofUserDataPurger>();
        return services;
    }
}
