using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrdinaryGeeks.PriceProof.BackgroundJobs;
using OrdinaryGeeks.PriceProof.Detection;
using OrdinaryGeeks.PriceProof.Notifications;
using OrdinaryGeeks.PriceProof.Persistence;
using OrdinaryGeeks.PriceProof.Photos;
using OrdinaryGeeks.PriceProof.Reputation;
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

        var blobConn = cfg["PriceProof:BlobStorage:ConnectionString"] ?? "UseDevelopmentStorage=true";
        var blobContainer = cfg["PriceProof:BlobStorage:ContainerName"] ?? "priceproof-photos";
        services.AddSingleton<IPhotoStorage>(_ => new AzureBlobPhotoStorage(blobConn, blobContainer));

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

        return services;
    }
}
