namespace ParkingApp.Models.DTOs;

public class LotStateDTO
{
    public int TotalSpots { get; set; }
    public int OccupiedSpots { get; set; }
    public int FreeSpots { get; set; }
    public List<SpotDTO> Spots { get; set; } = [];
}
