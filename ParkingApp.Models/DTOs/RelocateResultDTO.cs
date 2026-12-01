namespace ParkingApp.Models.DTOs;

public class RelocateResultDTO
{
    public required string Plate { get; set; }
    public int PreviousSpotNumber { get; set; }
    public int SpotNumber { get; set; }
}
