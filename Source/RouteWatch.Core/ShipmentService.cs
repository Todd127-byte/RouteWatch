using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace RouteWatch.Core;

public sealed class ShipmentService(HttpClient http, DbContextOptions<ShipmentDb> database)
{
    private sealed record ApiShipment(string? TrackingNumber, string? BranchCode, string? Origin,
        string? Destination, string? Status, DateTimeOffset? LastUpdatedUtc);
    private sealed record ApiResponse(string? BranchCode, ApiShipment[]? Shipments);

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await using var db = new ShipmentDb(database);
        await db.Database.EnsureCreatedAsync(cancellationToken);
        await EnsureUniqueIdentityIndexAsync(db, cancellationToken);
    }

    public async Task<IReadOnlyList<Shipment>> GetBranchAsync(string branch, CancellationToken cancellationToken = default)
    {
        if (!ShipmentRules.ValidBranch(branch)) throw new ArgumentException("Enter a branch such as BR-001.");
        await using var db = new ShipmentDb(database);
        return await db.Shipments.AsNoTracking()
            .Where(x => x.BranchCode == branch)
            .OrderBy(x => x.TrackingNumber).ToListAsync(cancellationToken);
    }

    public async Task<int> RefreshAsync(string baseAddress, string branch, CancellationToken cancellationToken = default, bool useDelayTestEndpoint = false)
    {
        if (!ShipmentRules.ValidBranch(branch)) throw new ArgumentException("Enter a branch such as BR-001.");
        if (!Uri.TryCreate(baseAddress, UriKind.Absolute, out var root) ||
            (root.Scheme != Uri.UriSchemeHttp && root.Scheme != Uri.UriSchemeHttps))
            throw new ArgumentException("Enter an absolute HTTP or HTTPS service address.");
        await InitializeAsync(cancellationToken);
        var path = useDelayTestEndpoint ? "/api/test/shipments?branchCode=" : "/api/shipments?branchCode=";
        var uri = new Uri(root, path + Uri.EscapeDataString(branch) + (useDelayTestEndpoint ? "&mode=delay" : ""));
        using var response = await http.GetAsync(uri, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"HubLink returned HTTP {(int)response.StatusCode} ({response.ReasonPhrase}).",
                null,
                response.StatusCode);
        }

        ApiResponse? payload;
        try
        {
            payload = await response.Content.ReadFromJsonAsync<ApiResponse>(cancellationToken);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("HubLink returned malformed shipment JSON.", exception);
        }

        if (payload?.BranchCode != branch || payload.Shipments is null)
            throw new InvalidDataException("The response is missing shipment data or does not match the requested branch.");
        var unique = new HashSet<string>(StringComparer.Ordinal);
        foreach (var s in payload.Shipments)
        {
            if (s is null || string.IsNullOrWhiteSpace(s.TrackingNumber) || s.BranchCode != branch ||
                string.IsNullOrWhiteSpace(s.Origin) || string.IsNullOrWhiteSpace(s.Destination) ||
                !ShipmentRules.Statuses.Contains(s.Status, StringComparer.Ordinal) ||
                s.LastUpdatedUtc is null || s.LastUpdatedUtc.Value.Offset != TimeSpan.Zero || !unique.Add(s.TrackingNumber))
                throw new InvalidDataException("The service returned invalid or duplicate shipment data.");
        }
        await using var db = new ShipmentDb(database);
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        var existing = await db.Shipments
            .Where(s => s.BranchCode == branch)
            .ToDictionaryAsync(s => s.TrackingNumber, StringComparer.Ordinal, cancellationToken);
        foreach (var item in payload.Shipments)
        {
            if (!existing.TryGetValue(item.TrackingNumber!, out var saved))
            {
                saved = new Shipment { BranchCode = branch, TrackingNumber = item.TrackingNumber! };
                db.Shipments.Add(saved);
                existing.Add(saved.TrackingNumber, saved);
            }

            saved.Origin = item.Origin!; saved.Destination = item.Destination!;
            saved.Status = item.Status!; saved.LastUpdatedUtc = item.LastUpdatedUtc!.Value;
        }
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return payload.Shipments.Length;
    }

    private static async Task EnsureUniqueIdentityIndexAsync(ShipmentDb db, CancellationToken cancellationToken)
    {
        const string indexName = "IX_Shipments_BranchCode_TrackingNumber";
        await db.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            var connection = db.Database.GetDbConnection();
            await using var indexQuery = connection.CreateCommand();
            indexQuery.CommandText = "PRAGMA index_list('Shipments');";
            var hasUniqueIndex = false;
            var hasIndex = false;
            await using (var reader = await indexQuery.ExecuteReaderAsync(cancellationToken))
            {
                while (await reader.ReadAsync(cancellationToken))
                {
                    if (!string.Equals(reader.GetString(1), indexName, StringComparison.Ordinal)) continue;
                    hasIndex = true;
                    hasUniqueIndex = reader.GetInt32(2) == 1;
                    break;
                }
            }

            if (hasUniqueIndex) return;

            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            if (hasIndex)
            {
                await db.Database.ExecuteSqlRawAsync($"DROP INDEX IF EXISTS \"{indexName}\";", cancellationToken);
            }

            // Earlier starter builds allowed duplicate identities. Retain the last inserted
            // record for each identity before enforcing the corrected database constraint.
            await db.Database.ExecuteSqlRawAsync(
                "DELETE FROM \"Shipments\" WHERE \"Id\" NOT IN (SELECT MAX(\"Id\") FROM \"Shipments\" GROUP BY \"BranchCode\", \"TrackingNumber\");",
                cancellationToken);
            await db.Database.ExecuteSqlRawAsync(
                $"CREATE UNIQUE INDEX IF NOT EXISTS \"{indexName}\" ON \"Shipments\" (\"BranchCode\", \"TrackingNumber\");",
                cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }
}
