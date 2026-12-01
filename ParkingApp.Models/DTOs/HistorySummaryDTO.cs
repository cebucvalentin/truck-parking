namespace ParkingApp.Models.DTOs;

public class HistorySummaryDTO
{
    public required string Plate { get; set; }
    public int SessionCount { get; set; }

    /// <summary>Sum of durations for closed sessions only.</summary>
    public TimeSpan CompletedDuration { get; set; }

    /// <summary>Entry time of the plate's currently open session, if any.</summary>
    public DateTime? OpenSessionEntryTimeUtc { get; set; }
}
