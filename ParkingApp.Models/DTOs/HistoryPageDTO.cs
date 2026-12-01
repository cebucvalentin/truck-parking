using ParkingApp.Models.Helpers;

namespace ParkingApp.Models.DTOs;

public class HistoryPageDTO
{
    public List<HistoryEntryDTO> Items { get; set; } = [];
    public PaginationInfo Pagination { get; set; } = new();
    public HistorySummaryDTO? Summary { get; set; }
}
