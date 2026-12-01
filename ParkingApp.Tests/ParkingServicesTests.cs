using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ParkingApp.Models.Contexts;
using ParkingApp.Models.DTOs;
using ParkingApp.Models.Helpers;
using ParkingApp.Models.Models;
using ParkingApp.Services.Repositories;
using ParkingApp.Services.Services;

namespace ParkingApp.Tests;

public sealed class ParkingServicesTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ParkingDbContext _db;

    public ParkingServicesTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _db = new ParkingDbContext(new DbContextOptionsBuilder<ParkingDbContext>()
            .UseSqlite(_connection)
            .Options);
        _db.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private ParkingServices CreateServices(int totalSpots = 3)
    {
        _db.Spots.AddRange(Enumerable.Range(1, totalSpots).Select(n => new ParkingSpot { Number = n, IsActive = true }));
        _db.SaveChanges();

        var repository = new ParkingRepository(_db, NullLogger<ParkingRepository>.Instance);
        return new ParkingServices(
            repository,
            _db,
            Options.Create(new ParkingConfig { TotalSpots = totalSpots }),
            NullLogger<ParkingServices>.Instance);
    }

    private static PlateRequestDTO Plate(string? plate, int? spotNumber = null, string? country = null) =>
        new() { Plate = plate, SpotNumber = spotNumber, Country = country };

    [Fact]
    public async Task Entry_records_the_supplied_country()
    {
        var services = CreateServices();

        var result = await services.RegisterEntryAsync(Plate("AAA111", country: "România"));

        Assert.Equal("România", result.data!.Country);
    }

    [Fact]
    public async Task Entry_defaults_to_unknown_country_when_none_is_supplied()
    {
        var services = CreateServices();

        var result = await services.RegisterEntryAsync(Plate("AAA111"));

        Assert.Equal(ParkingSession.UnknownCountry, result.data!.Country);
    }

    [Fact]
    public async Task Entry_assigns_lowest_free_spot()
    {
        var services = CreateServices();

        var first = await services.RegisterEntryAsync(Plate("AAA111"));
        var second = await services.RegisterEntryAsync(Plate("BBB222"));

        Assert.Equal(1, first.data!.SpotNumber);
        Assert.Equal(2, second.data!.SpotNumber);

        await services.RegisterExitAsync(Plate("AAA111"));
        var third = await services.RegisterEntryAsync(Plate("CCC333"));

        Assert.Equal(1, third.data!.SpotNumber);
    }

    [Fact]
    public async Task Entry_is_rejected_when_lot_is_full()
    {
        var services = CreateServices(totalSpots: 2);

        await services.RegisterEntryAsync(Plate("AAA111"));
        await services.RegisterEntryAsync(Plate("BBB222"));
        var third = await services.RegisterEntryAsync(Plate("CCC333"));

        Assert.Same(ErrorMessages.LotFull, third.error);
        Assert.Null(third.data);
    }

    [Fact]
    public async Task Entry_is_rejected_when_plate_is_already_inside()
    {
        var services = CreateServices();

        await services.RegisterEntryAsync(Plate("AAA111"));
        var again = await services.RegisterEntryAsync(Plate("AAA111"));

        Assert.Same(ErrorMessages.AlreadyInside, again.error);
    }

    [Fact]
    public async Task Entry_normalizes_the_plate()
    {
        var services = CreateServices();

        var result = await services.RegisterEntryAsync(Plate(" b 12-3xy "));

        Assert.Equal("B123XY", result.data!.Plate);

        var duplicate = await services.RegisterEntryAsync(Plate("B123XY"));
        Assert.Same(ErrorMessages.AlreadyInside, duplicate.error);
    }

    [Fact]
    public async Task Entry_uses_the_manually_chosen_spot_instead_of_auto_assigning()
    {
        var services = CreateServices();

        var result = await services.RegisterEntryAsync(Plate("AAA111", spotNumber: 3));

        Assert.Null(result.error);
        Assert.Equal(3, result.data!.SpotNumber);
        Assert.Null(result.data.RequestedSpotNumber);
        Assert.Null(result.data.ReassignmentReason);
    }

    [Fact]
    public async Task Entry_reassigns_when_the_manually_chosen_spot_is_already_occupied()
    {
        var services = CreateServices();

        await services.RegisterEntryAsync(Plate("AAA111", spotNumber: 2));
        var reassigned = await services.RegisterEntryAsync(Plate("BBB222", spotNumber: 2));

        Assert.Null(reassigned.error);
        Assert.NotNull(reassigned.data);
        Assert.NotEqual(2, reassigned.data!.SpotNumber);
        Assert.Equal(2, reassigned.data.RequestedSpotNumber);
        Assert.NotNull(reassigned.data.ReassignmentReason);
    }

    [Fact]
    public async Task Entry_reassigns_when_the_manually_chosen_spot_is_inactive()
    {
        var services = CreateServices(totalSpots: 3);
        _db.Spots.First(s => s.Number == 2).IsActive = false;
        _db.SaveChanges();

        var result = await services.RegisterEntryAsync(Plate("AAA111", spotNumber: 2));

        Assert.Null(result.error);
        Assert.NotNull(result.data);
        Assert.NotEqual(2, result.data!.SpotNumber);
        Assert.Equal(2, result.data.RequestedSpotNumber);
        Assert.NotNull(result.data.ReassignmentReason);
    }

    [Fact]
    public async Task Entry_reassigns_when_the_manually_chosen_spot_number_does_not_exist()
    {
        var services = CreateServices(totalSpots: 3);

        var result = await services.RegisterEntryAsync(Plate("AAA111", spotNumber: 99));

        Assert.Null(result.error);
        Assert.NotNull(result.data);
        Assert.Equal(99, result.data!.RequestedSpotNumber);
        Assert.NotNull(result.data.ReassignmentReason);
    }

    [Fact]
    public async Task Entry_is_rejected_as_lot_full_when_the_manually_chosen_spot_is_unavailable_and_no_free_spot_exists()
    {
        var services = CreateServices(totalSpots: 1);

        await services.RegisterEntryAsync(Plate("AAA111", spotNumber: 1));
        var result = await services.RegisterEntryAsync(Plate("BBB222", spotNumber: 1));

        Assert.Same(ErrorMessages.LotFull, result.error);
        Assert.Null(result.data);
    }

    [Fact]
    public async Task Entry_reassigns_the_loser_of_a_concurrent_request_for_the_same_spot()
    {
        var services = CreateServices(totalSpots: 3);

        var first = await services.RegisterEntryAsync(Plate("AAA111", spotNumber: 2));
        var second = await services.RegisterEntryAsync(Plate("BBB222", spotNumber: 2));

        Assert.Null(first.error);
        Assert.Null(second.error);
        Assert.Equal(2, first.data!.SpotNumber);
        Assert.NotEqual(2, second.data!.SpotNumber);
        Assert.Equal(2, second.data.RequestedSpotNumber);
    }

    [Fact]
    public async Task Entry_with_empty_plate_is_rejected()
    {
        var services = CreateServices();

        var result = await services.RegisterEntryAsync(Plate("   "));

        Assert.Same(ErrorMessages.InvalidPlate, result.error);
    }

    [Fact]
    public async Task Exit_closes_the_session_and_reports_duration()
    {
        var services = CreateServices();

        var entry = await services.RegisterEntryAsync(Plate("AAA111"));
        var exit = await services.RegisterExitAsync(Plate("AAA111"));

        Assert.Null(exit.error);
        Assert.Equal(entry.data!.SpotNumber, exit.data!.SpotNumber);
        Assert.True(exit.data.ExitTimeUtc >= exit.data.EntryTimeUtc);
        Assert.Equal(exit.data.ExitTimeUtc - exit.data.EntryTimeUtc, exit.data.Duration);
        Assert.True(exit.data.Duration >= TimeSpan.Zero);
    }

    [Fact]
    public async Task Relocate_moves_the_truck_to_the_destination_spot()
    {
        var services = CreateServices(totalSpots: 3);

        var entry = await services.RegisterEntryAsync(Plate("AAA111", spotNumber: 1));
        var result = await services.RelocateAsync(new RelocateRequestDTO { SourceSpotNumber = 1, DestinationSpotNumber = 3 });

        Assert.Null(result.error);
        Assert.Equal("AAA111", result.data!.Plate);
        Assert.Equal(1, result.data.PreviousSpotNumber);
        Assert.Equal(3, result.data.SpotNumber);

        var lot = await services.GetLotStateAsync();
        Assert.False(lot.data!.Spots.First(s => s.Number == 1).IsOccupied);
        Assert.True(lot.data.Spots.First(s => s.Number == 3).IsOccupied);
        Assert.Equal(entry.data!.EntryTimeUtc, lot.data.Spots.First(s => s.Number == 3).EntryTimeUtc);
    }

    [Fact]
    public async Task Relocate_fails_when_source_spot_has_no_active_truck()
    {
        var services = CreateServices(totalSpots: 3);

        var result = await services.RelocateAsync(new RelocateRequestDTO { SourceSpotNumber = 1, DestinationSpotNumber = 2 });

        Assert.Same(ErrorMessages.SourceSpotEmpty, result.error);
        Assert.Null(result.data);
    }

    [Fact]
    public async Task Relocate_fails_when_destination_spot_is_occupied()
    {
        var services = CreateServices(totalSpots: 3);

        await services.RegisterEntryAsync(Plate("AAA111", spotNumber: 1));
        await services.RegisterEntryAsync(Plate("BBB222", spotNumber: 2));
        var result = await services.RelocateAsync(new RelocateRequestDTO { SourceSpotNumber = 1, DestinationSpotNumber = 2 });

        Assert.Same(ErrorMessages.DestinationSpotOccupied, result.error);
        Assert.Null(result.data);

        var lot = await services.GetLotStateAsync();
        Assert.Equal("AAA111", lot.data!.Spots.First(s => s.Number == 1).Plate);
    }

    [Fact]
    public async Task Relocate_fails_when_destination_spot_is_inactive()
    {
        var services = CreateServices(totalSpots: 3);
        _db.Spots.First(s => s.Number == 2).IsActive = false;
        _db.SaveChanges();

        await services.RegisterEntryAsync(Plate("AAA111", spotNumber: 1));
        var result = await services.RelocateAsync(new RelocateRequestDTO { SourceSpotNumber = 1, DestinationSpotNumber = 2 });

        Assert.Same(ErrorMessages.DestinationSpotInactive, result.error);
        Assert.Null(result.data);
    }

    [Fact]
    public async Task Exit_for_unknown_plate_is_rejected()
    {
        var services = CreateServices();

        var result = await services.RegisterExitAsync(Plate("GHOST1"));

        Assert.Same(ErrorMessages.NotInside, result.error);
    }

    [Fact]
    public async Task Lot_state_reports_totals_and_spot_occupancy()
    {
        var services = CreateServices(totalSpots: 3);

        await services.RegisterEntryAsync(Plate("AAA111"));
        await services.RegisterEntryAsync(Plate("BBB222"));
        await services.RegisterExitAsync(Plate("AAA111"));

        var lot = await services.GetLotStateAsync();

        Assert.Null(lot.error);
        Assert.Equal(3, lot.data!.TotalSpots);
        Assert.Equal(1, lot.data.OccupiedSpots);
        Assert.Equal(2, lot.data.FreeSpots);
        Assert.Equal(3, lot.data.Spots.Count);
        Assert.False(lot.data.Spots[0].IsOccupied);
        Assert.True(lot.data.Spots[1].IsOccupied);
        Assert.Equal("BBB222", lot.data.Spots[1].Plate);
    }

    [Fact]
    public async Task History_lists_ongoing_stays_first_then_completed_newest_first()
    {
        var services = CreateServices();

        await services.RegisterEntryAsync(Plate("AAA111"));
        await services.RegisterExitAsync(Plate("AAA111"));
        await services.RegisterEntryAsync(Plate("BBB222"));
        await services.RegisterExitAsync(Plate("BBB222"));
        await services.RegisterEntryAsync(Plate("STILL1")); // ongoing — listed first

        var all = await services.GetHistoryAsync(null);
        Assert.Equal(3, all.data!.Items.Count);
        Assert.Equal("STILL1", all.data.Items[0].Plate);
        Assert.Null(all.data.Items[0].ExitTimeUtc);
        Assert.Null(all.data.Items[0].Duration);
        Assert.Equal("BBB222", all.data.Items[1].Plate);
        Assert.NotNull(all.data.Items[1].ExitTimeUtc);
        Assert.Equal("AAA111", all.data.Items[2].Plate);

        var filtered = await services.GetHistoryAsync("aaa");
        Assert.Single(filtered.data!.Items);
        Assert.Equal("AAA111", filtered.data!.Items[0].Plate);
    }

    [Fact]
    public async Task History_is_paginated_with_max_pages_and_total_count()
    {
        var services = CreateServices();

        foreach (var plate in new[] { "AAA111", "BBB222", "CCC333" })
        {
            await services.RegisterEntryAsync(Plate(plate));
            await services.RegisterExitAsync(Plate(plate));
        }

        var firstPage = await services.GetHistoryAsync(null, offset: 0, postsPerPage: 2);
        Assert.Equal(2, firstPage.data!.Items.Count);
        Assert.Equal(2, firstPage.data.Pagination.MaxPages);
        Assert.Equal(3, firstPage.data.Pagination.TotalCount);

        var secondPage = await services.GetHistoryAsync(null, offset: 2, postsPerPage: 2);
        Assert.Single(secondPage.data!.Items);
        Assert.Equal("AAA111", secondPage.data.Items[0].Plate); // oldest exit lands on the last page

        var invalidOffset = await services.GetHistoryAsync(null, offset: -1, postsPerPage: 2);
        Assert.Same(ErrorMessages.BadRequest, invalidOffset.error);

        var invalidPageSize = await services.GetHistoryAsync(null, offset: 0, postsPerPage: 100);
        Assert.Same(ErrorMessages.BadRequest, invalidPageSize.error);
    }

    [Fact]
    public async Task Summary_is_included_for_exact_plate_match_with_only_completed_stays()
    {
        var services = CreateServices();

        await services.RegisterEntryAsync(Plate("AAA111"));
        await services.RegisterExitAsync(Plate("AAA111"));
        await services.RegisterEntryAsync(Plate("AAA111"));
        await services.RegisterExitAsync(Plate("AAA111"));
        await services.RegisterEntryAsync(Plate("AAA111"));
        await services.RegisterExitAsync(Plate("AAA111"));

        var result = await services.GetHistoryAsync("AAA111");

        var summary = result.data!.Summary;
        Assert.NotNull(summary);
        Assert.Equal("AAA111", summary!.Plate);
        Assert.Equal(3, summary.SessionCount);
        Assert.Null(summary.OpenSessionEntryTimeUtc);
        Assert.True(summary.CompletedDuration >= TimeSpan.Zero);

        var expected = result.data.Items
            .Where(i => i.ExitTimeUtc != null)
            .Aggregate(TimeSpan.Zero, (acc, i) => acc + i.Duration!.Value);
        Assert.Equal(expected, summary.CompletedDuration);
    }

    [Fact]
    public async Task Summary_includes_elapsed_time_of_a_currently_open_session()
    {
        var services = CreateServices();

        await services.RegisterEntryAsync(Plate("AAA111"));
        await services.RegisterExitAsync(Plate("AAA111"));
        var openEntry = await services.RegisterEntryAsync(Plate("AAA111"));

        var result = await services.GetHistoryAsync("AAA111");

        var summary = result.data!.Summary;
        Assert.NotNull(summary);
        Assert.Equal(2, summary!.SessionCount);
        Assert.Equal(openEntry.data!.EntryTimeUtc, summary.OpenSessionEntryTimeUtc);
    }

    [Fact]
    public async Task Summary_is_omitted_when_filter_matches_multiple_plates()
    {
        var services = CreateServices();

        await services.RegisterEntryAsync(Plate("AAA111"));
        await services.RegisterExitAsync(Plate("AAA111"));
        await services.RegisterEntryAsync(Plate("AAA222"));
        await services.RegisterExitAsync(Plate("AAA222"));

        var result = await services.GetHistoryAsync("AAA");

        Assert.Equal(2, result.data!.Items.Count);
        Assert.Null(result.data.Summary);
    }

    [Fact]
    public async Task Summary_is_omitted_when_filter_matches_no_plate()
    {
        var services = CreateServices();

        await services.RegisterEntryAsync(Plate("AAA111"));
        await services.RegisterExitAsync(Plate("AAA111"));

        var result = await services.GetHistoryAsync("GHOST1");

        Assert.Empty(result.data!.Items);
        Assert.Null(result.data.Summary);
    }

    [Fact]
    public async Task Summary_is_omitted_for_empty_filter()
    {
        var services = CreateServices();

        await services.RegisterEntryAsync(Plate("AAA111"));
        await services.RegisterExitAsync(Plate("AAA111"));

        var result = await services.GetHistoryAsync(null);

        Assert.Null(result.data!.Summary);
    }

    [Fact]
    public async Task Summary_matches_regardless_of_case_and_separators()
    {
        var services = CreateServices();

        await services.RegisterEntryAsync(Plate("B123XYZ"));
        await services.RegisterExitAsync(Plate("B123XYZ"));

        var result = await services.GetHistoryAsync("b-123 xyz");

        var summary = result.data!.Summary;
        Assert.NotNull(summary);
        Assert.Equal("B123XYZ", summary!.Plate);
        Assert.Equal(1, summary.SessionCount);
    }

    [Fact]
    public async Task Summary_reflects_all_sessions_regardless_of_pagination()
    {
        var services = CreateServices();

        for (var i = 0; i < 5; i++)
        {
            await services.RegisterEntryAsync(Plate("AAA111"));
            await services.RegisterExitAsync(Plate("AAA111"));
        }

        var secondPage = await services.GetHistoryAsync("AAA111", offset: 2, postsPerPage: 2);

        Assert.Equal(2, secondPage.data!.Items.Count);
        var summary = secondPage.data.Summary;
        Assert.NotNull(summary);
        Assert.Equal(5, summary!.SessionCount);
    }
}
