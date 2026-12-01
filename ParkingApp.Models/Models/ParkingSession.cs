namespace ParkingApp.Models.Models;

public class ParkingSession
{
    public const string UnknownCountry = "Unknown";

    public long Id { get; set; }
    public required string PlateNumber { get; set; }
    public int SpotNumber { get; set; }
    public DateTime EntryTimeUtc { get; set; }
    public DateTime? ExitTimeUtc { get; set; }
    public string Country { get; set; } = UnknownCountry;
}
