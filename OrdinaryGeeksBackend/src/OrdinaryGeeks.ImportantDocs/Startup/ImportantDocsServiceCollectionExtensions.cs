using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrdinaryGeeks.ImportantDocs.Crypto;
using OrdinaryGeeks.ImportantDocs.Persistence;
using OrdinaryGeeks.ImportantDocs.Services;
using OrdinaryGeeks.Shared.Identity;
using OrdinaryGeeks.Shared.Media;

namespace OrdinaryGeeks.ImportantDocs.Startup;

public static class ImportantDocsServiceCollectionExtensions
{
    public static IServiceCollection AddImportantDocsModule(this IServiceCollection services, IConfiguration cfg)
    {
        services.AddDbContext<ImportantDocsDbContext>(o =>
            o.UseSqlServer(cfg.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_ImportantDocs")));

        // Cipher options are validated lazily inside DocumentCipher's ctor —
        // doing it here would block the EF design-time tools (migrations,
        // updates) from spinning up the host on a fresh checkout that hasn't
        // configured ImportantDocs:MasterKey yet.
        var cipherOpt = cfg.GetSection("ImportantDocs").Get<DocumentCipherOptions>() ?? new DocumentCipherOptions();
        services.AddSingleton(cipherOpt);
        services.AddSingleton<DocumentCipher>();

        services.AddR2ObjectStorage(cfg);
        services.AddScoped<IUserDataPurger, ImportantDocsUserDataPurger>();
        return services;
    }
}
