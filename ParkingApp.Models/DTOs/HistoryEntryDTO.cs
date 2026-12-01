namespace ParkingApp.Models.DTOs;

public class HistoryEntryDTO
{
    public long Id { get; set; }
    public required string Plate { get; set; }
    public int SpotNumber { get; set; }
    public required string Country { get; set; }
    public DateTime EntryTimeUtc { get; set; }

    /// <summary>Null while the truck is still inside the lot.</summary>
    public DateTime? ExitTimeUtc { get; set; }

    /// <summary>Total stay; null while the truck is still inside.</summary>
    public TimeSpan? Duration { get; set; }
}
