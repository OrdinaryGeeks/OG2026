using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;
using OrdinaryGeeks.PriceProof.Persistence;
using System.Text;
using System.Xml;

namespace OrdinaryGeeks.PriceProof.BackgroundJobs;

public class SitemapOptions
{
    public TimeSpan Interval { get; set; } = TimeSpan.FromHours(6);
    public string PublicBaseUrl { get; set; } = "https://priceproof.example";
    public string OutputPath { get; set; } = "wwwroot/sitemap.xml";
    public int MaxUrls { get; set; } = 50_000;
}

/// <summary>
/// Periodically regenerates sitemap.xml listing all public items by slug.
/// </summary>
public class SitemapBuilder : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly SitemapOptions _opts;
    private readonly ILogger<SitemapBuilder> _log;

    public SitemapBuilder(IServiceProvider services, SitemapOptions opts, ILogger<SitemapBuilder> log)
    {
        _services = services;
        _opts = opts;
        _log = log;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try { await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken); }
        catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await BuildAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _log.LogError(ex, "Sitemap build failed");
            }

            try { await Task.Delay(_opts.Interval, stoppingToken); }
            catch (OperationCanceledException) { return; }
        }
    }

    private async Task BuildAsync(CancellationToken ct)
    {
        using var scope = _services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PriceProofDbContext>();

        var items = await db.Items
            .Where(i => i.IsPublic)
            .OrderByDescending(i => i.CreatedAt)
            .Take(_opts.MaxUrls)
            .Select(i => new { i.Slug, i.CreatedAt })
            .ToListAsync(ct);

        var sb = new StringBuilder();
        var settings = new XmlWriterSettings { Indent = true, Async = true };
        using (var sw = new StringWriter(sb))
        using (var w = XmlWriter.Create(sw, settings))
        {
            await w.WriteStartDocumentAsync();
            w.WriteStartElement("urlset", "http://www.sitemaps.org/schemas/sitemap/0.9");

            // Home page
            w.WriteStartElement("url");
            w.WriteElementString("loc", _opts.PublicBaseUrl);
            w.WriteElementString("changefreq", "daily");
            w.WriteEndElement();

            foreach (var i in items)
            {
                w.WriteStartElement("url");
                w.WriteElementString("loc", $"{_opts.PublicBaseUrl}/items/{i.Slug}");
                w.WriteElementString("lastmod", i.CreatedAt.ToString("yyyy-MM-dd"));
                w.WriteElementString("changefreq", "daily");
                w.WriteEndElement();
            }

            w.WriteEndElement();
            await w.WriteEndDocumentAsync();
        }

        var directory = Path.GetDirectoryName(_opts.OutputPath);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        await File.WriteAllTextAsync(_opts.OutputPath, sb.ToString(), ct);

        _log.LogInformation("Sitemap regenerated with {Count} items", items.Count);
    }
}
