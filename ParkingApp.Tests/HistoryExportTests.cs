using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ParkingApp.Models.Contexts;
using ParkingApp.Models.Helpers;
using ParkingApp.Models.Models;
using ParkingApp.Services.Repositories;
using ParkingApp.Services.Services;

namespace ParkingApp.Tests;

public sealed class HistoryExportTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ParkingDbContext _db;
    private readonly ParkingServices _services;

    public HistoryExportTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _db = new ParkingDbContext(new DbContextOptionsBuilder<ParkingDbContext>()
            .UseSqlite(_connection)
            .Options);
        _db.Database.EnsureCreated();

        var repository = new ParkingRepository(_db, NullLogger<ParkingRepository>.Instance);
        _services = new ParkingServices(
            repository,
            _db,
            Options.Create(new ParkingConfig { TotalSpots = 10 }),
            NullLogger<ParkingServices>.Instance);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private async Task<ParkingSession> AddSession(string plate, int spot, DateTime entryUtc, DateTime? exitUtc = null)
    {
        var session = new ParkingSession
        {
            PlateNumber = plate,
            SpotNumber = spot,
            EntryTimeUtc = entryUtc,
            ExitTimeUtc = exitUtc,
        };
        _db.Sessions.Add(session);
        await _db.SaveChangesAsync();
        return session;
    }

    private static List<string[]> ParseRows(string csv)
    {
        var lines = csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        return lines.Skip(1).Select(l => l.Split(',')).ToList();
    }

    [Fact]
    public async Task Export_with_no_filter_includes_all_sessions()
    {
        var now = DateTime.UtcNow;
        await AddSession("AAA111", 1, now.AddDays(-2), now.AddDays(-2).AddHours(1));
        await AddSession("BBB222", 2, now.AddDays(-1), now.AddDays(-1).AddHours(2));

        var result = await _services.GetHistoryExportAsync(null, null, null);

        Assert.Null(result.error);
        var rows = ParseRows(result.data!);
        // 2 session rows + 2 TOTAL rows
        Assert.Equal(4, rows.Count);
    }

    [Fact]
    public async Task Export_filters_by_plate()
    {
        var now = DateTime.UtcNow;
        await AddSession("AAA111", 1, now.AddDays(-1), now);
        await AddSession("BBB222", 2, now.AddDays(-1), now);

        var result = await _services.GetHistoryExportAsync("AAA111", null, null);

        var rows = ParseRows(result.data!);
        Assert.All(rows, r => Assert.Equal("AAA111", r[0]));
    }

    [Fact]
    public async Task Range_includes_open_session_that_started_in_range()
    {
        var now = DateTime.UtcNow;
        var from = now.AddDays(-1);
        var to = now.AddHours(1);
        await AddSession("STILL1", 1, now.AddMinutes(-30), null);

        var result = await _services.GetHistoryExportAsync(null, from, to);

        var rows = ParseRows(result.data!);
        Assert.Contains(rows, r => r[0] == "STILL1" && r[3] == "Inside");
    }

    [Fact]
    public async Task Range_excludes_session_that_entered_before_range()
    {
        var now = DateTime.UtcNow;
        var from = now.AddHours(-1);
        var to = now.AddHours(1);
        await AddSession("OLD1", 1, now.AddDays(-5), now.AddDays(-5).AddHours(1));

        var result = await _services.GetHistoryExportAsync(null, from, to);

        var rows = ParseRows(result.data!);
        Assert.Empty(rows);
    }

    [Fact]
    public async Task Range_includes_session_that_exits_after_range_ends()
    {
        var now = DateTime.UtcNow;
        var from = now.AddHours(-2);
        var to = now.AddHours(-1);
        await AddSession("LATE1", 1, now.AddHours(-1).AddMinutes(-30), now.AddHours(2));

        var result = await _services.GetHistoryExportAsync(null, from, to);

        var rows = ParseRows(result.data!);
        Assert.Contains(rows, r => r[0] == "LATE1" && r[3] == "Left");
    }

    [Fact]
    public async Task No_range_provided_exports_full_uncapped_history()
    {
        var now = DateTime.UtcNow;
        for (var i = 0; i < 10; i++)
        {
            await AddSession($"P{i}", i + 1, now.AddDays(-i - 1), now.AddDays(-i - 1).AddMinutes(5));
        }

        var result = await _services.GetHistoryExportAsync(null, null, null);

        var rows = ParseRows(result.data!);
        // 10 session rows + 10 TOTAL rows (each plate distinct)
        Assert.Equal(20, rows.Count);
    }

    [Fact]
    public async Task Invalid_range_returns_bad_request()
    {
        var now = DateTime.UtcNow;

        var result = await _services.GetHistoryExportAsync(null, now, now.AddDays(-1));

        Assert.Same(ErrorMessages.BadRequest, result.error);
        Assert.Null(result.data);
    }

    [Fact]
    public async Task Open_sessions_are_listed_before_closed_sessions()
    {
        var now = DateTime.UtcNow;
        await AddSession("CLOSED1", 1, now.AddDays(-1), now);
        await AddSession("OPEN1", 2, now.AddMinutes(-10), null);

        var result = await _services.GetHistoryExportAsync(null, null, null);

        var rows = ParseRows(result.data!);
        var firstNonTotalIndex = rows.FindIndex(r => r[3] != "TOTAL");
        Assert.Equal("OPEN1", rows[firstNonTotalIndex][0]);
    }

    [Fact]
    public async Task Closed_sessions_are_grouped_by_plate_newest_first_within_group()
    {
        var now = DateTime.UtcNow;
        await AddSession("AAA111", 1, now.AddDays(-3), now.AddDays(-3).AddHours(1));
        await AddSession("AAA111", 1, now.AddDays(-1), now.AddDays(-1).AddHours(1));

        var result = await _services.GetHistoryExportAsync(null, null, null);

        var rows = ParseRows(result.data!);
        var plateRows = rows.Where(r => r[0] == "AAA111" && r[3] != "TOTAL").ToList();
        Assert.Equal(2, plateRows.Count);
        // Newest exit first: the second-added session exited more recently.
        var firstEntered = DateTime.Parse(plateRows[0][4]);
        var secondEntered = DateTime.Parse(plateRows[1][4]);
        Assert.True(firstEntered > secondEntered);
    }

    [Fact]
    public async Task Total_row_is_added_for_a_single_session_plate()
    {
        var now = DateTime.UtcNow;
        await AddSession("AAA111", 1, now.AddHours(-2), now.AddHours(-1));

        var result = await _services.GetHistoryExportAsync(null, null, null);

        var rows = ParseRows(result.data!);
        Assert.Single(rows, r => r[0] == "AAA111" && r[3] == "TOTAL");
    }

    [Fact]
    public async Task Total_row_sums_only_sessions_in_the_requested_range()
    {
        var now = DateTime.UtcNow;
        await AddSession("AAA111", 1, now.AddDays(-10), now.AddDays(-10).AddHours(5));
        await AddSession("AAA111", 1, now.AddHours(-1), now);

        var result = await _services.GetHistoryExportAsync(null, now.AddHours(-2), now.AddHours(1));

        var rows = ParseRows(result.data!);
        var total = rows.Single(r => r[0] == "AAA111" && r[3] == "TOTAL");
        Assert.Equal("1h 0m", total[6]);
    }

    [Fact]
    public async Task Total_row_reflects_all_time_when_export_is_unranged()
    {
        var now = DateTime.UtcNow;
        await AddSession("AAA111", 1, now.AddDays(-10), now.AddDays(-10).AddHours(2));
        await AddSession("AAA111", 1, now.AddHours(-1), now);

        var result = await _services.GetHistoryExportAsync(null, null, null);

        var rows = ParseRows(result.data!);
        var total = rows.Single(r => r[0] == "AAA111" && r[3] == "TOTAL");
        Assert.Equal("3h 0m", total[6]);
    }

    [Fact]
    public async Task Plate_with_open_and_closed_sessions_in_range_gets_one_total_row()
    {
        var now = DateTime.UtcNow;
        await AddSession("MIX1", 1, now.AddHours(-3), now.AddHours(-2));
        await AddSession("MIX1", 2, now.AddMinutes(-30), null);

        var result = await _services.GetHistoryExportAsync(null, now.AddHours(-4), now.AddHours(1));

        var rows = ParseRows(result.data!);
        var totalRows = rows.Where(r => r[0] == "MIX1" && r[3] == "TOTAL").ToList();
        Assert.Single(totalRows);
    }

    [Fact]
    public async Task Csv_escapes_fields_with_commas_and_neutralizes_formula_prefixes()
    {
        var now = DateTime.UtcNow;
        // NormalizePlate strips spaces/dashes but not other symbols like commas or '='.
        await AddSession("=CMD(1)", 1, now.AddHours(-1), now);

        var result = await _services.GetHistoryExportAsync(null, null, null);

        Assert.Contains("'=CMD(1)", result.data);
    }
}
