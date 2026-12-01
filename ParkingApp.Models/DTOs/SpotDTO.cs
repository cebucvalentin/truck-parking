namespace ParkingApp.Models.DTOs;

public class SpotDTO
{
    public int Number { get; set; }
    public bool IsOccupied { get; set; }
    public string? Plate { get; set; }
    public string? Country { get; set; }
    public DateTime? EntryTimeUtc { get; set; }
}
