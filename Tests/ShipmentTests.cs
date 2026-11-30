using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic.FileIO;
using RouteWatch.Core;
using RouteWatch.Desktop;
using Xunit;

namespace RouteWatch.Tests;

public sealed class ShipmentTests
{
    private const string ServiceAddress = "http://localhost:5080";

    [Fact]
    public async Task TC01_ValidApiResponseIsSavedAndUnexpectedBranchIsRejected()
    {
        await using var environment = new TestEnvironment();
        await environment.Service.InitializeAsync();
        Assert.Empty(await environment.Service.GetBranchAsync("BR-001"));

        environment.Handler.Body = TestEnvironment.Fixture("branch-001.json");
        Assert.Equal(2, await environment.Service.RefreshAsync(ServiceAddress, "BR-001"));

        var request = Assert.IsType<Uri>(environment.Handler.LastRequest);
        Assert.Equal("/api/shipments", request.AbsolutePath);
        Assert.Equal("?branchCode=BR-001", request.Query);
        var saved = await environment.Service.GetBranchAsync("BR-001");
        Assert.Equal(2, saved.Count);

        var first = Assert.Single(saved, s => s.TrackingNumber == "TRACK-01");
        Assert.Equal("BR-001", first.BranchCode);
        Assert.Equal("Cagayan de Oro", first.Origin);
        Assert.Equal("Valencia", first.Destination);
        Assert.Equal("Pending", first.Status);
        Assert.Equal(DateTimeOffset.Parse("2026-11-10T08:30:00Z", CultureInfo.InvariantCulture), first.LastUpdatedUtc);
        Assert.Equal(TimeSpan.Zero, first.LastUpdatedUtc.Offset);

        var second = Assert.Single(saved, s => s.TrackingNumber == "TRACK-02");
        Assert.Equal("BR-001", second.BranchCode);
        Assert.Equal("Depot, North", second.Origin);
        Assert.Equal("Dock \"A\"", second.Destination);
        Assert.Equal("InTransit", second.Status);
        Assert.Equal(DateTimeOffset.Parse("2026-11-10T09:15:00Z", CultureInfo.InvariantCulture), second.LastUpdatedUtc);
        Assert.Equal(TimeSpan.Zero, second.LastUpdatedUtc.Offset);

        var beforeUnexpectedResponse = Snapshot(saved);
        environment.Handler.Body = TestEnvironment.Fixture("branch-002.json");
        await Assert.ThrowsAsync<InvalidDataException>(() => environment.Service.RefreshAsync(ServiceAddress, "BR-001"));
        Assert.Equal(beforeUnexpectedResponse, Snapshot(await environment.Service.GetBranchAsync("BR-001")));
    }

    [Fact]
    public async Task TC02_HttpFailureReportsFailureAndPreservesSavedRecords()
    {
        await using var environment = new TestEnvironment();
        environment.Handler.Body = TestEnvironment.Fixture("branch-001.json");
        await environment.Service.RefreshAsync(ServiceAddress, "BR-001");
        var before = Snapshot(await environment.Service.GetBranchAsync("BR-001"));

        environment.Handler.Status = System.Net.HttpStatusCode.ServiceUnavailable;
        environment.Handler.Body = TestEnvironment.Fixture("empty-001.json");
        var exception = await Assert.ThrowsAsync<HttpRequestException>(
            () => environment.Service.RefreshAsync(ServiceAddress, "BR-001"));

        Assert.Contains("503", exception.Message, StringComparison.Ordinal);
        Assert.Equal(before, Snapshot(await environment.Service.GetBranchAsync("BR-001")));
    }

    [Fact]
    public async Task TC03_InvalidJsonReportsFailureAndPreservesExistingInformation()
    {
        await using var environment = new TestEnvironment();
        environment.Handler.Body = TestEnvironment.Fixture("branch-001.json");
        await environment.Service.RefreshAsync(ServiceAddress, "BR-001");
        var before = Snapshot(await environment.Service.GetBranchAsync("BR-001"));

        environment.Handler.Body = TestEnvironment.Fixture("invalid.json");
        var exception = await Assert.ThrowsAsync<InvalidDataException>(
            () => environment.Service.RefreshAsync(ServiceAddress, "BR-001"));

        Assert.Contains("malformed", exception.Message, StringComparison.OrdinalIgnoreCase);
        var after = await environment.Service.GetBranchAsync("BR-001");
        Assert.Equal(before, Snapshot(after));
        Assert.Contains(after, s => s.TrackingNumber == "TRACK-01" && s.Origin == "Cagayan de Oro");
    }

    [Fact]
    public async Task TC04_RefreshIsIdempotentAndRetainsOmittedShipments()
    {
        await using var environment = new TestEnvironment();
        environment.Handler.Body = TestEnvironment.Fixture("branch-001.json");
        Assert.Equal(2, await environment.Service.RefreshAsync(ServiceAddress, "BR-001"));
        Assert.Equal(2, (await environment.Service.GetBranchAsync("BR-001")).Count);

        Assert.Equal(2, await environment.Service.RefreshAsync(ServiceAddress, "BR-001"));
        Assert.Equal(2, (await environment.Service.GetBranchAsync("BR-001")).Count);

        environment.Handler.Body = TestEnvironment.Fixture("branch-001-update.json");
        Assert.Equal(2, await environment.Service.RefreshAsync(ServiceAddress, "BR-001"));
        var updated = await environment.Service.GetBranchAsync("BR-001");
        Assert.Equal(3, updated.Count);
        var track01 = Assert.Single(updated, s => s.TrackingNumber == "TRACK-01");
        Assert.Equal("Cagayan de Oro", track01.Origin);
        Assert.Equal("Valencia", track01.Destination);
        Assert.Equal("Delivered", track01.Status);
        Assert.Equal(DateTimeOffset.Parse("2026-11-12T10:00:00Z", CultureInfo.InvariantCulture), track01.LastUpdatedUtc);
        Assert.Equal(TimeSpan.Zero, track01.LastUpdatedUtc.Offset);
        Assert.Contains(updated, s => s.TrackingNumber == "TRACK-03" &&
            s.Origin == "Iligan" && s.Destination == "Butuan" && s.Status == "Exception" &&
            s.LastUpdatedUtc == DateTimeOffset.Parse("2026-11-12T11:00:00Z", CultureInfo.InvariantCulture));
        var retainedTrack02 = Assert.Single(updated, s => s.TrackingNumber == "TRACK-02");
        Assert.Equal("InTransit", retainedTrack02.Status);
        Assert.Equal(DateTimeOffset.Parse("2026-11-10T09:15:00Z", CultureInfo.InvariantCulture), retainedTrack02.LastUpdatedUtc);
        Assert.Equal(3, updated.Select(s => (s.BranchCode, s.TrackingNumber)).Distinct().Count());

        await using (var duplicateContext = new ShipmentDb(environment.Options))
        {
            duplicateContext.Shipments.Add(new Shipment { BranchCode = "BR-001", TrackingNumber = "TRACK-01" });
            await Assert.ThrowsAsync<DbUpdateException>(() => duplicateContext.SaveChangesAsync());
        }

        environment.Handler.Body = TestEnvironment.Fixture("empty-001.json");
        Assert.Equal(0, await environment.Service.RefreshAsync(ServiceAddress, "BR-001"));
        var afterEmpty = await environment.Service.GetBranchAsync("BR-001");
        Assert.Equal(3, afterEmpty.Count);
        Assert.Equal(Snapshot(updated), Snapshot(afterEmpty));
    }

    [Fact]
    public async Task TC05_BranchesKeepSeparateTrackingRecordsAndBranchScopedSummaries()
    {
        await using var environment = new TestEnvironment();
        environment.Handler.Body = TestEnvironment.Fixture("branch-001.json");
        await environment.Service.RefreshAsync(ServiceAddress, "BR-001");
        environment.Handler.Body = TestEnvironment.Fixture("branch-002.json");
        await environment.Service.RefreshAsync(ServiceAddress, "BR-002");

        var branch001 = await environment.Service.GetBranchAsync("BR-001");
        var branch002 = await environment.Service.GetBranchAsync("BR-002");
        Assert.Equal(2, branch001.Count);
        Assert.All(branch001, s => Assert.Equal("BR-001", s.BranchCode));
        Assert.Single(branch002);
        Assert.All(branch002, s => Assert.Equal("BR-002", s.BranchCode));
        Assert.Equal("Cagayan de Oro", Assert.Single(branch001, s => s.TrackingNumber == "TRACK-01").Origin);
        Assert.Equal("Davao", Assert.Single(branch002, s => s.TrackingNumber == "TRACK-01").Origin);

        var viewModel = new MainViewModel(environment.Service);
        viewModel.BranchCode = "BR-001";
        await viewModel.LoadCommand.ExecuteAsync(null);
        Assert.Equal(2, viewModel.TotalCount);
        Assert.Equal(1, viewModel.InTransitCount);
        viewModel.SelectedStatus = "InTransit";
        Assert.Equal(new[] { "TRACK-02" }, viewModel.VisibleShipments.Select(s => s.TrackingNumber));

        viewModel.BranchCode = "BR-002";
        await viewModel.LoadCommand.ExecuteAsync(null);
        Assert.Equal(1, viewModel.TotalCount);
        Assert.Equal(0, viewModel.InTransitCount);
        Assert.Equal(1, viewModel.DeliveredCount);
        Assert.Empty(viewModel.VisibleShipments);
        viewModel.SelectedStatus = "All";
        Assert.Equal(new[] { "TRACK-01" }, viewModel.VisibleShipments.Select(s => s.TrackingNumber));
        Assert.Equal("Davao", Assert.Single(viewModel.VisibleShipments).Origin);
    }

    [Fact]
    public async Task TC06_FilterChangesDisplayButSummaryCountsWholeBranch()
    {
        await using var environment = new TestEnvironment();
        environment.Handler.Body = TestEnvironment.Fixture("branch-001.json");
        await environment.Service.RefreshAsync(ServiceAddress, "BR-001");
        var viewModel = new MainViewModel(environment.Service);
        viewModel.BranchCode = "BR-001";

        await viewModel.LoadCommand.ExecuteAsync(null);
        Assert.Equal(new[] { "TRACK-01", "TRACK-02" }, viewModel.VisibleShipments.Select(s => s.TrackingNumber));
        Assert.Equal(2, viewModel.TotalCount);
        Assert.Equal(1, viewModel.PendingCount);
        Assert.Equal(1, viewModel.InTransitCount);
        Assert.Equal(0, viewModel.DeliveredCount);
        Assert.Equal(0, viewModel.ExceptionCount);

        viewModel.SelectedStatus = "InTransit";
        Assert.Equal(new[] { "TRACK-02" }, viewModel.VisibleShipments.Select(s => s.TrackingNumber));
        Assert.Equal(1, viewModel.VisibleCount);
        Assert.Equal(2, viewModel.TotalCount);
        Assert.Equal(1, viewModel.PendingCount);
        Assert.Equal(1, viewModel.InTransitCount);
        Assert.Equal(0, viewModel.DeliveredCount);
        Assert.Equal(0, viewModel.ExceptionCount);

        viewModel.SelectedStatus = "All";
        Assert.Equal(new[] { "TRACK-01", "TRACK-02" }, viewModel.VisibleShipments.Select(s => s.TrackingNumber));
        Assert.Equal(2, viewModel.VisibleCount);
        Assert.Equal(2, viewModel.TotalCount);
    }

    [Fact]
    public void TC07_CsvExportPreservesSubsetOrderValuesAndEscapesSpecialFields()
    {
        var allBranchShipments = new[]
        {
            new Shipment
            {
                TrackingNumber = "TRACK, \"quoted\"",
                BranchCode = "BR-001",
                Origin = "Depot,\r\n\"North\"",
                Destination = "Dock \"A\", Bay 2\nReceiving",
                Status = "InTransit",
                LastUpdatedUtc = DateTimeOffset.Parse("2026-11-30T02:59:00+08:00", CultureInfo.InvariantCulture)
            },
            new Shipment
            {
                TrackingNumber = "TRACK-SECOND",
                BranchCode = "BR-001",
                Origin = "Iligan",
                Destination = "Butuan",
                Status = "InTransit",
                LastUpdatedUtc = DateTimeOffset.Parse("2026-11-30T11:00:00Z", CultureInfo.InvariantCulture)
            },
            new Shipment
            {
                TrackingNumber = "NOT-DISPLAYED",
                BranchCode = "BR-001",
                Origin = "Hidden origin",
                Destination = "Hidden destination",
                Status = "Pending",
                LastUpdatedUtc = DateTimeOffset.Parse("2026-11-30T12:00:00Z", CultureInfo.InvariantCulture)
            }
        };

        var displayed = ShipmentReports.Filter(allBranchShipments, "InTransit");
        var csv = ShipmentReports.Csv(displayed);
        var records = ParseCsv(csv);
        Assert.Equal(new[] { "TrackingNumber", "Origin", "Destination", "Status", "LastUpdatedUtc" }, records[0]);
        Assert.Equal(3, records.Count);
        Assert.Equal(new[]
        {
            "TRACK, \"quoted\"", "Depot,\r\n\"North\"", "Dock \"A\", Bay 2\nReceiving", "InTransit", "2026-11-29T18:59:00Z"
        }, records[1]);
        Assert.Equal(new[] { "TRACK-SECOND", "Iligan", "Butuan", "InTransit", "2026-11-30T11:00:00Z" }, records[2]);
        Assert.DoesNotContain("NOT-DISPLAYED", csv, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TC08_ShipmentsPersistAcrossSeparateDatabaseContexts()
    {
        await using var environment = new TestEnvironment();
        environment.Handler.Body = TestEnvironment.Fixture("branch-001.json");
        await environment.Service.RefreshAsync(ServiceAddress, "BR-001");

        List<ShipmentSnapshot> persisted;
        await using (var firstSession = new ShipmentDb(environment.Options))
        {
            persisted = Snapshot(await firstSession.Shipments.AsNoTracking()
                .Where(s => s.BranchCode == "BR-001")
                .OrderBy(s => s.TrackingNumber)
                .ToListAsync());
        }

        await using var reopenedSession = new ShipmentDb(environment.Options);
        var reopened = await reopenedSession.Shipments.AsNoTracking()
            .Where(s => s.BranchCode == "BR-001")
            .OrderBy(s => s.TrackingNumber)
            .ToListAsync();
        Assert.Equal(persisted, Snapshot(reopened));
        Assert.Equal(2, reopened.Count);
        Assert.All(reopened, s => Assert.Equal("BR-001", s.BranchCode));
        Assert.Equal("Cagayan de Oro", Assert.Single(reopened, s => s.TrackingNumber == "TRACK-01").Origin);
        Assert.Equal("Depot, North", Assert.Single(reopened, s => s.TrackingNumber == "TRACK-02").Origin);
    }

    [Fact]
    public async Task LegacyDatabaseUpgradeKeepsLatestDuplicateAndEnforcesIdentityIndex()
    {
        await using var environment = new TestEnvironment();
        await using (var legacyDatabase = new ShipmentDb(environment.Options))
        {
            await legacyDatabase.Database.ExecuteSqlRawAsync(
                "CREATE TABLE \"Shipments\" (\"Id\" INTEGER NOT NULL CONSTRAINT \"PK_Shipments\" PRIMARY KEY AUTOINCREMENT, \"TrackingNumber\" TEXT NOT NULL, \"BranchCode\" TEXT NOT NULL, \"Origin\" TEXT NOT NULL, \"Destination\" TEXT NOT NULL, \"Status\" TEXT NOT NULL, \"LastUpdatedUtc\" TEXT NOT NULL);");
            await legacyDatabase.Database.ExecuteSqlRawAsync(
                "CREATE INDEX \"IX_Shipments_BranchCode_TrackingNumber\" ON \"Shipments\" (\"BranchCode\", \"TrackingNumber\");");
            await legacyDatabase.Database.ExecuteSqlRawAsync(
                "INSERT INTO \"Shipments\" (\"Id\", \"TrackingNumber\", \"BranchCode\", \"Origin\", \"Destination\", \"Status\", \"LastUpdatedUtc\") VALUES (1, 'TRACK-LEGACY', 'BR-001', 'Old origin', 'Old destination', 'Pending', '2026-11-10T08:00:00.0000000+00:00'), (2, 'TRACK-LEGACY', 'BR-001', 'Current origin', 'Current destination', 'InTransit', '2026-11-10T09:00:00.0000000+00:00');");
        }

        await environment.Service.InitializeAsync();
        var migrated = await environment.Service.GetBranchAsync("BR-001");
        var retained = Assert.Single(migrated);
        Assert.Equal(2, retained.Id);
        Assert.Equal("TRACK-LEGACY", retained.TrackingNumber);
        Assert.Equal("BR-001", retained.BranchCode);
        Assert.Equal("Current origin", retained.Origin);
        Assert.Equal("Current destination", retained.Destination);
        Assert.Equal("InTransit", retained.Status);
        Assert.Equal(DateTimeOffset.Parse("2026-11-10T09:00:00Z", CultureInfo.InvariantCulture), retained.LastUpdatedUtc);
    }

    private static List<ShipmentSnapshot> Snapshot(IEnumerable<Shipment> shipments) => shipments
        .OrderBy(s => s.BranchCode, StringComparer.Ordinal)
        .ThenBy(s => s.TrackingNumber, StringComparer.Ordinal)
        .Select(s => new ShipmentSnapshot(s.Id, s.BranchCode, s.TrackingNumber, s.Origin, s.Destination, s.Status, s.LastUpdatedUtc))
        .ToList();

    private static List<string[]> ParseCsv(string csv)
    {
        using var text = new StringReader(csv);
        using var parser = new TextFieldParser(text)
        {
            TextFieldType = FieldType.Delimited,
            HasFieldsEnclosedInQuotes = true,
            TrimWhiteSpace = false
        };
        parser.SetDelimiters(",");
        var rows = new List<string[]>();
        while (!parser.EndOfData)
        {
            rows.Add(parser.ReadFields() ?? throw new InvalidDataException("CSV parser returned an empty record."));
        }

        return rows;
    }

    private sealed record ShipmentSnapshot(
        int Id,
        string BranchCode,
        string TrackingNumber,
        string Origin,
        string Destination,
        string Status,
        DateTimeOffset LastUpdatedUtc);
}
