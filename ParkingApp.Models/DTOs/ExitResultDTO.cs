namespace ParkingApp.Models.DTOs;

public class ExitResultDTO
{
    public required string Plate { get; set; }
    public int SpotNumber { get; set; }
    public required string Country { get; set; }
    public DateTime EntryTimeUtc { get; set; }
    public DateTime ExitTimeUtc { get; set; }
    public TimeSpan Duration { get; set; }
}
