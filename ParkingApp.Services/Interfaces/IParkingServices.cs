using ParkingApp.Models.DTOs;
using ParkingApp.Models.Helpers;

namespace ParkingApp.Services.Interfaces;

public interface IParkingServices
{
    public Task<APIResponse<EntryResultDTO?>> RegisterEntryAsync(PlateRequestDTO model);
    public Task<APIResponse<ExitResultDTO?>> RegisterExitAsync(PlateRequestDTO model);
    public Task<APIResponse<RelocateResultDTO?>> RelocateAsync(RelocateRequestDTO model);
    public Task<APIResponse<LotStateDTO?>> GetLotStateAsync();
    public Task<APIResponse<HistoryPageDTO?>> GetHistoryAsync(string? plate, int? offset = null, int? postsPerPage = null);
    public Task<APIResponse<string?>> GetHistoryExportAsync(string? plate, DateTime? fromUtc, DateTime? toUtc);
    public Task<APIResponse<List<AdminSpotDTO>?>> GetAllSpotsAsync();
    public Task<APIResponse<AdminSpotDTO?>> AddSpotAsync();
    public Task<APIResponse<bool>> RemoveSpotAsync(int number);
    public Task<APIResponse<bool>> RestoreSpotAsync(int number);
}
