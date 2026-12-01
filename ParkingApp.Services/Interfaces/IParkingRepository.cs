using ParkingApp.Models.Models;

namespace ParkingApp.Services.Interfaces;

public interface IParkingRepository
{
    public Task<List<ParkingSession>> GetOpenSessionsAsync();
    public Task<ParkingSession?> GetOpenSessionByPlateAsync(string plate);
    public Task<ParkingSession?> GetOpenSessionBySpotAsync(int spotNumber);
    public Task<long?> AddSessionAsync(ParkingSession session);
    public Task<bool> SaveSessionChangesAsync();
    public Task<(List<ParkingSession> Sessions, int TotalCount)> GetSessionsPagedAsync(string? plateContains, int offset, int take);
    public Task<List<ParkingSession>> GetSessionsByExactPlateAsync(string plate);
    public Task<List<ParkingSession>> GetSessionsForExportAsync(string? plateContains, DateTime? entryFromUtc, DateTime? entryToUtc);

    public Task<List<ParkingSpot>> GetAllSpotsAsync();
    public Task<List<ParkingSpot>> GetActiveSpotsAsync();
    public Task<ParkingSpot?> GetSpotByNumberAsync(int number);
    public Task<int> GetHighestSpotNumberAsync();
    public Task<ParkingSpot> AddSpotAsync(int number);
    public Task<bool> SetSpotActiveAsync(int number, bool isActive);
    public Task<bool> IsSpotOccupiedAsync(int number);
}
