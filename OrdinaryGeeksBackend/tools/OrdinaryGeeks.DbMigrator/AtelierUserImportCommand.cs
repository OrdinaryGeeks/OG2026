using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrdinaryGeeks.Atelier.Persistence;
using OrdinaryGeeks.Shared.Identity;
using OrdinaryGeeks.Shared.Persistence;

namespace OrdinaryGeeks.DbMigrator;

/// <summary>
/// One-shot importer: legacy <c>atelier.Users</c> rows → <c>AspNetUsers</c>.
///
/// <para>
/// <strong>What this does, exactly:</strong> for every row in the legacy
/// users table whose Email isn't already in AspNetUsers, creates a new
/// <see cref="ApplicationUser"/> with the imported DisplayName/Email and
/// also rewrites any Atelier section rows that reference the OLD Guid
/// ClientId/OwnerId to the new Identity user-id string. Passwords are NOT
/// migrated (different hash format); imported users must use the password
/// reset flow on first login. The importer marks them with
/// <see cref="ApplicationUser.LockoutEnabled"/> = false and leaves
/// <c>PasswordHash</c> null — Identity treats null as "no local password,
/// must reset".
/// </para>
///
/// <para>
/// <strong>Legacy schema (assumed)</strong>: the runner reads rows via raw
/// SQL because the legacy table is not modeled as an EF entity. The
/// expected column shape is documented on <see cref="LegacyUserRow"/>;
/// override the schema/table names via
/// <c>AtelierUserImport:Schema</c> and <c>AtelierUserImport:Table</c> if
/// the legacy database uses different names. If the actual legacy schema
/// has additional/renamed columns, edit <see cref="LegacyUserRow"/> and
/// the SELECT in <see cref="LoadLegacyUsersAsync"/> to match.
/// </para>
///
/// <para>
/// <strong>Idempotency</strong>: re-runnable. Existing AspNetUsers entries
/// (matched by Email, case-insensitive) are skipped. The Atelier-row
/// rebind is also idempotent: rows already pointing at the new string id
/// are passed over.
/// </para>
///
/// <para>
/// <strong>Dry run</strong>: pass <c>--dry-run</c> to plan without writing.
/// Useful for spot-checking the legacy column mapping in a staging env.
/// </para>
/// </summary>
internal sealed class AtelierUserImportCommand
{
    private readonly IServiceProvider _services;
    private readonly ILogger _log;

    public AtelierUserImportCommand(IServiceProvider services, ILogger log)
    {
        _services = services;
        _log = log;
    }

    /// <summary>
    /// Mirror of the legacy <c>atelier.Users</c> row shape. If the real
    /// table has different column names, change the SELECT in
    /// <see cref="LoadLegacyUsersAsync"/> rather than renaming these fields
    /// — keeping the C# names canonical avoids ripple changes in the
    /// rebind step.
    /// </summary>
    private sealed record LegacyUserRow(
        Guid Id,
        string Email,
        string DisplayName,
        string? Role,
        DateTime CreatedAt);

    public async Task<int> RunAsync(string[] args)
    {
        bool dryRun = args.Any(a => a == "--dry-run");

        await using var scope = _services.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        var cfg = sp.GetRequiredService<IConfiguration>();
        var app = sp.GetRequiredService<AppDbContext>();
        var atelier = sp.GetRequiredService<AtelierDbContext>();

        var sourceConn = cfg["AtelierUserImport:ConnectionString"]
            ?? cfg.GetConnectionString("Default")
            ?? throw new InvalidOperationException(
                "Need either AtelierUserImport:ConnectionString or ConnectionStrings:Default.");
        var schema = cfg["AtelierUserImport:Schema"] ?? "atelier_legacy";
        var table = cfg["AtelierUserImport:Table"] ?? "Users";

        _log.LogInformation(
            "Reading legacy users from [{Schema}].[{Table}] (dry-run={Dry}).",
            schema, table, dryRun);

        List<LegacyUserRow> legacy;
        try
        {
            legacy = await LoadLegacyUsersAsync(sourceConn, schema, table);
        }
        catch (SqlException ex) when (ex.Number is 208 /* invalid object name */ or 4060)
        {
            _log.LogError(ex,
                "Legacy table [{Schema}].[{Table}] not found. Set AtelierUserImport:Schema / :Table or :ConnectionString to point at the legacy database.",
                schema, table);
            return 1;
        }
        _log.LogInformation("Found {Count} legacy users.", legacy.Count);

        // Pre-load existing AspNetUsers emails for an O(1) skip check.
        var existingEmails = await app.Users
            .Where(u => u.Email != null)
            .Select(u => u.Email!.ToLower())
            .ToListAsync();
        var existingSet = new HashSet<string>(existingEmails, StringComparer.OrdinalIgnoreCase);

        int created = 0, skippedExisting = 0, skippedInvalid = 0, rebinds = 0;
        // (legacyGuid → newIdentityId) so the rebind step doesn't re-query.
        var idMap = new Dictionary<Guid, string>();

        foreach (var row in legacy)
        {
            if (string.IsNullOrWhiteSpace(row.Email))
            {
                _log.LogWarning("Skipping legacy user {Id}: empty email.", row.Id);
                skippedInvalid++;
                continue;
            }
            if (existingSet.Contains(row.Email))
            {
                // Already migrated — look up the existing id so the rebind
                // step still finds the right target.
                var existing = await app.Users
                    .Where(u => u.Email!.ToLower() == row.Email.ToLower())
                    .Select(u => u.Id)
                    .FirstOrDefaultAsync();
                if (existing is not null) idMap[row.Id] = existing;
                skippedExisting++;
                continue;
            }

            var user = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString("D"),
                UserName = row.Email,
                NormalizedUserName = row.Email.ToUpperInvariant(),
                Email = row.Email,
                NormalizedEmail = row.Email.ToUpperInvariant(),
                EmailConfirmed = true,
                SecurityStamp = Guid.NewGuid().ToString("D"),
                ConcurrencyStamp = Guid.NewGuid().ToString("D"),
                DisplayName = row.DisplayName,
                CreatedAt = row.CreatedAt == default ? DateTime.UtcNow : row.CreatedAt,
                // PasswordHash left null → user must use reset flow on first login.
                // LockoutEnabled stays at the AspNetUsers default; we don't
                // pre-lock these accounts because they need to be able to
                // request a password reset.
            };
            idMap[row.Id] = user.Id;
            if (!dryRun) app.Users.Add(user);
            created++;
        }

        if (!dryRun && created > 0) await app.SaveChangesAsync();
        _log.LogInformation(
            "User import phase: created={Created} skippedExisting={SE} skippedInvalid={SI}",
            created, skippedExisting, skippedInvalid);

        // Phase 2: rebind Atelier rows that pointed at legacy Guid ids.
        // ClientId / OwnerId are stored as varchar(450) in the new schema —
        // legacy callers wrote the Guid as a "D"-formatted string. Skip any
        // value that's already a non-Guid (already migrated or a real
        // Identity id).
        rebinds += await RebindStringFkAsync(
            atelier.Vendors, "Vendors.OwnerId", v => v.OwnerId, (v, s) => v.OwnerId = s, idMap, dryRun);
        rebinds += await RebindStringFkAsync(
            atelier.Subscriptions, "Subscriptions.ClientId", s => s.ClientId, (s, x) => s.ClientId = x, idMap, dryRun);
        rebinds += await RebindStringFkAsync(
            atelier.Bookings, "Bookings.ClientId", b => b.ClientId, (b, x) => b.ClientId = x, idMap, dryRun);
        rebinds += await RebindStringFkAsync(
            atelier.Reviews, "Reviews.ClientId", r => r.ClientId, (r, x) => r.ClientId = x, idMap, dryRun);
        // DeviceRegistration / RefreshToken UserIds aren't bound to a legacy
        // Guid (they were either empty or already Identity strings under the
        // new pipeline) — left alone deliberately.

        if (!dryRun && rebinds > 0) await atelier.SaveChangesAsync();
        _log.LogInformation("Rebind phase: rewrote {Count} foreign-key strings.", rebinds);

        if (dryRun)
            _log.LogInformation("DRY RUN — no changes saved. Re-run without --dry-run to apply.");

        return 0;
    }

    /// <summary>
    /// Raw-SQL load of the legacy table. The table isn't on any EF model so
    /// we ADO-net it. Casts the GUID column via SqlClient's built-in mapping;
    /// callers should not run this against an untrusted schema string —
    /// <paramref name="schema"/> and <paramref name="table"/> are formatted
    /// into the SELECT with bracket-quoting to keep the standard SQL
    /// injection vectors out, but they're still operator-supplied.
    /// </summary>
    private static async Task<List<LegacyUserRow>> LoadLegacyUsersAsync(string conn, string schema, string table)
    {
        // Defensive: reject any bracket in the supplied names so brackets in
        // the SELECT format string can't be turned into nested identifiers.
        if (schema.Contains('[') || schema.Contains(']') ||
            table.Contains('[') || table.Contains(']'))
        {
            throw new ArgumentException(
                "Schema/table names must not contain bracket characters.");
        }
        var sql = $@"
            SELECT
                Id,
                Email,
                ISNULL(DisplayName, '') AS DisplayName,
                Role,
                CreatedAt
            FROM [{schema}].[{table}]";

        var rows = new List<LegacyUserRow>();
        await using var c = new SqlConnection(conn);
        await c.OpenAsync();
        await using var cmd = new SqlCommand(sql, c);
        await using var rdr = await cmd.ExecuteReaderAsync();
        while (await rdr.ReadAsync())
        {
            rows.Add(new LegacyUserRow(
                Id: rdr.GetGuid(0),
                Email: rdr.GetString(1),
                DisplayName: rdr.GetString(2),
                Role: rdr.IsDBNull(3) ? null : rdr.GetString(3),
                CreatedAt: rdr.IsDBNull(4) ? DateTime.UtcNow : rdr.GetDateTime(4)));
        }
        return rows;
    }

    /// <summary>
    /// Rewrites a string foreign-key column on every row of <paramref name="set"/>
    /// where the current value is a legacy Guid present in <paramref name="map"/>.
    /// </summary>
    private async Task<int> RebindStringFkAsync<T>(
        DbSet<T> set,
        string label,
        Func<T, string> read,
        Action<T, string> write,
        Dictionary<Guid, string> map,
        bool dryRun) where T : class
    {
        var all = await set.ToListAsync();
        int n = 0;
        foreach (var row in all)
        {
            var current = read(row);
            if (!Guid.TryParse(current, out var asGuid)) continue;
            if (!map.TryGetValue(asGuid, out var newId)) continue;
            if (!dryRun) write(row, newId);
            n++;
        }
        if (n > 0)
            _log.LogInformation("  {Label}: {Count} row(s) rebound.", label, n);
        return n;
    }
}
