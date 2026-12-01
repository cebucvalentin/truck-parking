namespace ParkingApp.Models.DTOs;

public class EntryResultDTO
{
    public required string Plate { get; set; }
    public int SpotNumber { get; set; }
    public DateTime EntryTimeUtc { get; set; }
    public required string Country { get; set; }

    /// <summary>The spot originally requested, if one was supplied and it was unavailable. Null when no spot was requested or the requested spot was used as-is.</summary>
    public int? RequestedSpotNumber { get; set; }

    /// <summary>Why the requested spot could not be used. Null when there was no reassignment.</summary>
    public string? ReassignmentReason { get; set; }
}
