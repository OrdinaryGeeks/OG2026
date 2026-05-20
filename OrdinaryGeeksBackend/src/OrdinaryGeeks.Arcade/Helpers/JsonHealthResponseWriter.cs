using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace OrdinaryGeeks.Arcade.Helpers;

/// <summary>
/// Structured JSON response writer for ASP.NET Core health endpoints.
///
/// <para>
/// The default response is plain text ("Healthy" / "Unhealthy"), which is
/// fine for a load balancer's binary up/down check but useless for ops
/// dashboards that want to know <em>which</em> dependency is failing.
/// This writer emits:
/// </para>
///
/// <code>
/// {
///   "status": "Healthy",
///   "totalDurationMs": 12,
///   "checks": [
///     { "name": "database", "status": "Healthy", "durationMs": 9, "description": null, "tags": ["ready"] }
///   ]
/// }
/// </code>
///
/// <para>
/// The HTTP status code mapping (200 for Healthy, 503 for Degraded/Unhealthy)
/// is unchanged from the framework default; only the body changes.
/// </para>
///
/// <para>
/// Wire it up via <see cref="HealthCheckOptions.ResponseWriter"/>:
/// </para>
/// <code>
/// app.MapHealthChecks("/health/ready", new HealthCheckOptions
/// {
///     Predicate = c => c.Tags.Contains("ready"),
///     ResponseWriter = JsonHealthResponseWriter.WriteAsync,
/// });
/// </code>
///
/// <para>
/// We don't include exception messages in the response body: they can leak
/// stack traces, schema names, and connection strings. Operators can read
/// the server log if they need detail; clients of /health get the bare
/// minimum needed to act.
/// </para>
/// </summary>
public static class JsonHealthResponseWriter
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false,
    };

    public static Task WriteAsync(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json; charset=utf-8";

        var payload = new
        {
            status = report.Status.ToString(),
            totalDurationMs = (long)report.TotalDuration.TotalMilliseconds,
            checks = report.Entries.Select(kv => new
            {
                name = kv.Key,
                status = kv.Value.Status.ToString(),
                durationMs = (long)kv.Value.Duration.TotalMilliseconds,
                description = kv.Value.Description,
                tags = kv.Value.Tags,
            }),
        };

        var json = JsonSerializer.Serialize(payload, SerializerOptions);
        return context.Response.WriteAsync(json);
    }
}
