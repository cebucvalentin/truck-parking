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

public sealed class SpotManagementTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ParkingDbContext _db;
    private readonly ParkingServices _services;

    public SpotManagementTests()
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
            Options.Create(new ParkingConfig { TotalSpots = 3 }),
            NullLogger<ParkingServices>.Instance);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private void SeedSpots(params int[] numbers)
    {
        _db.Spots.AddRange(numbers.Select(n => new ParkingSpot { Number = n, IsActive = true }));
        _db.SaveChanges();
    }

    private static PlateRequestDTO Plate(string? plate) => new() { Plate = plate };

    [Fact]
    public async Task AddSpot_appends_the_next_number()
    {
        SeedSpots(1, 2, 3);

        var result = await _services.AddSpotAsync();

        Assert.Null(result.error);
        Assert.Equal(4, result.data!.Number);
        Assert.True(result.data.IsActive);
    }

    [Fact]
    public async Task AddSpot_never_reuses_a_removed_number()
    {
        SeedSpots(1, 2, 3);
        await _services.RemoveSpotAsync(3);

        var result = await _services.AddSpotAsync();

        Assert.Equal(4, result.data!.Number);
    }

    [Fact]
    public async Task RemoveSpot_soft_deletes_an_empty_spot()
    {
        SeedSpots(1, 2, 3);

        var result = await _services.RemoveSpotAsync(2);

        Assert.Null(result.error);
        Assert.True(result.data);

        var spots = await _services.GetAllSpotsAsync();
        var removed = spots.data!.Single(s => s.Number == 2);
        Assert.False(removed.IsActive);
    }

    [Fact]
    public async Task RemoveSpot_is_blocked_while_occupied()
    {
        SeedSpots(1, 2, 3);
        await _services.RegisterEntryAsync(Plate("AAA111")); // takes spot 1

        var result = await _services.RemoveSpotAsync(1);

        Assert.Same(ErrorMessages.SpotOccupied, result.error);

        var spots = await _services.GetAllSpotsAsync();
        var spot1 = spots.data!.Single(s => s.Number == 1);
        Assert.True(spot1.IsActive);
    }

    [Fact]
    public async Task RemoveSpot_for_unknown_number_is_rejected()
    {
        SeedSpots(1, 2, 3);

        var result = await _services.RemoveSpotAsync(99);

        Assert.Same(ErrorMessages.SpotNotFound, result.error);
    }

    [Fact]
    public async Task RestoreSpot_reactivates_an_inactive_spot()
    {
        SeedSpots(1, 2, 3);
        await _services.RemoveSpotAsync(2);

        var result = await _services.RestoreSpotAsync(2);

        Assert.Null(result.error);
        Assert.True(result.data);

        var spots = await _services.GetAllSpotsAsync();
        var restored = spots.data!.Single(s => s.Number == 2);
        Assert.True(restored.IsActive);
    }

    [Fact]
    public async Task RestoreSpot_for_unknown_number_is_rejected()
    {
        SeedSpots(1, 2, 3);

        var result = await _services.RestoreSpotAsync(99);

        Assert.Same(ErrorMessages.SpotNotFound, result.error);
    }

    [Fact]
    public async Task GetAllSpots_includes_inactive_spots_with_occupancy()
    {
        SeedSpots(1, 2, 3);
        await _services.RegisterEntryAsync(Plate("AAA111")); // spot 1
        await _services.RemoveSpotAsync(2);

        var result = await _services.GetAllSpotsAsync();

        Assert.Equal(3, result.data!.Count);
        Assert.True(result.data.Single(s => s.Number == 1).IsOccupied);
        Assert.False(result.data.Single(s => s.Number == 2).IsActive);
        Assert.True(result.data.Single(s => s.Number == 3).IsActive);
    }

    [Fact]
    public async Task Entry_does_not_allocate_an_inactive_spot()
    {
        SeedSpots(1, 2, 3);
        await _services.RemoveSpotAsync(1);

        var result = await _services.RegisterEntryAsync(Plate("AAA111"));

        Assert.Equal(2, result.data!.SpotNumber);
    }

    [Fact]
    public async Task LotFull_considers_only_active_spots()
    {
        SeedSpots(1, 2, 3);
        await _services.RemoveSpotAsync(3);

        await _services.RegisterEntryAsync(Plate("AAA111"));
        await _services.RegisterEntryAsync(Plate("BBB222"));
        var third = await _services.RegisterEntryAsync(Plate("CCC333"));

        Assert.Same(ErrorMessages.LotFull, third.error);
    }

    [Fact]
    public async Task LotState_excludes_inactive_spots()
    {
        SeedSpots(1, 2, 3);
        await _services.RemoveSpotAsync(2);

        var lot = await _services.GetLotStateAsync();

        Assert.Equal(2, lot.data!.TotalSpots);
        Assert.Equal(2, lot.data.Spots.Count);
        Assert.DoesNotContain(lot.data.Spots, s => s.Number == 2);
    }
}
