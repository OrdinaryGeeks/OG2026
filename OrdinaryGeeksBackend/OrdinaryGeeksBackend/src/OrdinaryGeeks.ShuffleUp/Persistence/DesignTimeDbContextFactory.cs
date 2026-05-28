using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace OrdinaryGeeks.ShuffleUp.Persistence;

/// <summary>TEMPORARY — only used so `dotnet ef migrations add` can scaffold
/// against this library directly. Remove after generating the Initial migration;
/// runtime + migrate.ps1 use the Api host's registered DbContext.</summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ShuffleUpDbContext>
{
    public ShuffleUpDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<ShuffleUpDbContext>()
            .UseSqlServer("Server=localhost;Database=OrdinaryGeeks;Trusted_Connection=True;TrustServerCertificate=True;",
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_ShuffleUp"))
            .Options;
        return new ShuffleUpDbContext(options);
    }
}
