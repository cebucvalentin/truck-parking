using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ParkingApp.Models.Contexts;
using ParkingApp.Models.Models;
using ParkingApp.Services.Interfaces;

namespace ParkingApp.Services.Repositories;

public class ParkingRepository : IParkingRepository
{
    private readonly ParkingDbContext _parkingDbContext;
    private readonly ILogger<ParkingRepository> _logger;

    public ParkingRepository(ParkingDbContext parkingDbContext, ILogger<ParkingRepository> logger)
    {
        _parkingDbContext = parkingDbContext;
        _logger = logger;
    }

    public async Task<List<ParkingSession>> GetOpenSessionsAsync()
    {
        try
        {
            return await _parkingDbContext.Sessions
                .Where(s => s.ExitTimeUtc == null)
                .ToListAsync();
        }
        catch (Exception e)
        {
            _logger.LogError("[ParkingRepository.GetOpenSessionsAsync] -> {Message}", e.Message);
            throw;
        }
    }

    public async Task<ParkingSession?> GetOpenSessionByPlateAsync(string plate)
    {
        try
        {
            return await _parkingDbContext.Sessions
                .FirstOrDefaultAsync(s => s.ExitTimeUtc == null && s.PlateNumber == plate);
        }
        catch (Exception e)
        {
            _logger.LogError("[ParkingRepository.GetOpenSessionByPlateAsync] -> {Message}", e.Message);
            throw;
        }
    }

    public async Task<ParkingSession?> GetOpenSessionBySpotAsync(int spotNumber)
    {
        try
        {
            return await _parkingDbContext.Sessions
                .FirstOrDefaultAsync(s => s.ExitTimeUtc == null && s.SpotNumber == spotNumber);
        }
        catch (Exception e)
        {
            _logger.LogError("[ParkingRepository.GetOpenSessionBySpotAsync] -> {Message}", e.Message);
            throw;
        }
    }

    public async Task<long?> AddSessionAsync(ParkingSession session)
    {
        try
        {
            await _parkingDbContext.Sessions.AddAsync(session);
            var result = await _parkingDbContext.SaveChangesAsync();
            return result > 0 ? session.Id : null;
        }
        catch (Exception e)
        {
            _logger.LogError("[ParkingRepository.AddSessionAsync] -> {Message}", e.Message);
            throw;
        }
    }

    public async Task<bool> SaveSessionChangesAsync()
    {
        try
        {
            return await _parkingDbContext.SaveChangesAsync() > 0;
        }
        catch (Exception e)
        {
            _logger.LogError("[ParkingRepository.SaveSessionChangesAsync] -> {Message}", e.Message);
            throw;
        }
    }

    public async Task<(List<ParkingSession> Sessions, int TotalCount)> GetSessionsPagedAsync(string? plateContains, int offset, int take)
    {
        try
        {
            var query = _parkingDbContext.Sessions.AsQueryable();

            if (!string.IsNullOrEmpty(plateContains))
            {
                query = query.Where(s => s.PlateNumber.Contains(plateContains));
            }

            var totalCount = await query.CountAsync();

            // Trucks still inside first (newest entry first), then completed
            // stays newest exit first.
            var sessions = await query
                .OrderByDescending(s => s.ExitTimeUtc == null)
                .ThenByDescending(s => s.ExitTimeUtc ?? s.EntryTimeUtc)
                .Skip(offset)
                .Take(take)
                .ToListAsync();

            return (sessions, totalCount);
        }
        catch (Exception e)
        {
            _logger.LogError("[ParkingRepository.GetSessionsPagedAsync] -> {Message}", e.Message);
            throw;
        }
    }

    public async Task<List<ParkingSession>> GetSessionsByExactPlateAsync(string plate)
    {
        try
        {
            return await _parkingDbContext.Sessions
                .Where(s => s.PlateNumber == plate)
                .ToListAsync();
        }
        catch (Exception e)
        {
            _logger.LogError("[ParkingRepository.GetSessionsByExactPlateAsync] -> {Message}", e.Message);
            throw;
        }
    }

    public async Task<List<ParkingSession>> GetSessionsForExportAsync(string? plateContains, DateTime? entryFromUtc, DateTime? entryToUtc)
    {
        try
        {
            var query = _parkingDbContext.Sessions.AsQueryable();

            if (!string.IsNullOrEmpty(plateContains))
            {
                query = query.Where(s => s.PlateNumber.Contains(plateContains));
            }

            if (entryFromUtc.HasValue)
            {
                query = query.Where(s => s.EntryTimeUtc >= entryFromUtc.Value);
            }

            if (entryToUtc.HasValue)
            {
                query = query.Where(s => s.EntryTimeUtc <= entryToUtc.Value);
            }

            return await query.ToListAsync();
        }
        catch (Exception e)
        {
            _logger.LogError("[ParkingRepository.GetSessionsForExportAsync] -> {Message}", e.Message);
            throw;
        }
    }

    public async Task<List<ParkingSpot>> GetAllSpotsAsync()
    {
        try
        {
            return await _parkingDbContext.Spots
                .OrderBy(s => s.Number)
                .ToListAsync();
        }
        catch (Exception e)
        {
            _logger.LogError("[ParkingRepository.GetAllSpotsAsync] -> {Message}", e.Message);
            throw;
        }
    }

    public async Task<List<ParkingSpot>> GetActiveSpotsAsync()
    {
        try
        {
            return await _parkingDbContext.Spots
                .Where(s => s.IsActive)
                .OrderBy(s => s.Number)
                .ToListAsync();
        }
        catch (Exception e)
        {
            _logger.LogError("[ParkingRepository.GetActiveSpotsAsync] -> {Message}", e.Message);
            throw;
        }
    }

    public async Task<ParkingSpot?> GetSpotByNumberAsync(int number)
    {
        try
        {
            return await _parkingDbContext.Spots
                .FirstOrDefaultAsync(s => s.Number == number);
        }
        catch (Exception e)
        {
            _logger.LogError("[ParkingRepository.GetSpotByNumberAsync] -> {Message}", e.Message);
            throw;
        }
    }

    public async Task<int> GetHighestSpotNumberAsync()
    {
        try
        {
            return await _parkingDbContext.Spots.Select(s => (int?)s.Number).MaxAsync() ?? 0;
        }
        catch (Exception e)
        {
            _logger.LogError("[ParkingRepository.GetHighestSpotNumberAsync] -> {Message}", e.Message);
            throw;
        }
    }

    public async Task<ParkingSpot> AddSpotAsync(int number)
    {
        try
        {
            var spot = new ParkingSpot { Number = number, IsActive = true };
            await _parkingDbContext.Spots.AddAsync(spot);
            await _parkingDbContext.SaveChangesAsync();
            return spot;
        }
        catch (Exception e)
        {
            _logger.LogError("[ParkingRepository.AddSpotAsync] -> {Message}", e.Message);
            throw;
        }
    }

    public async Task<bool> SetSpotActiveAsync(int number, bool isActive)
    {
        try
        {
            var spot = await _parkingDbContext.Spots.FirstOrDefaultAsync(s => s.Number == number);
            if (spot == null)
            {
                return false;
            }

            spot.IsActive = isActive;
            await _parkingDbContext.SaveChangesAsync();
            return true;
        }
        catch (Exception e)
        {
            _logger.LogError("[ParkingRepository.SetSpotActiveAsync] -> {Message}", e.Message);
            throw;
        }
    }

    public async Task<bool> IsSpotOccupiedAsync(int number)
    {
        try
        {
            return await _parkingDbContext.Sessions
                .AnyAsync(s => s.SpotNumber == number && s.ExitTimeUtc == null);
        }
        catch (Exception e)
        {
            _logger.LogError("[ParkingRepository.IsSpotOccupiedAsync] -> {Message}", e.Message);
            throw;
        }
    }
}
