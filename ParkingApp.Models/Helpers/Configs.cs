namespace ParkingApp.Models.Helpers;

public class ErrorMessages
{
    // Classic HTTP error codes
    public static readonly ErrorDetails NotFound = new("404", "Not Found");
    public static readonly ErrorDetails BadRequest = new("400", "Bad Request");
    public static readonly ErrorDetails SomethingWentWrong = new("500", "Something went wrong");

    // Parking-specific error codes
    public static readonly ErrorDetails InvalidPlate = new("400", "Plate number is required");
    public static readonly ErrorDetails LotFull = new("409", "Lot is full — no free spots");
    public static readonly ErrorDetails AlreadyInside = new("409", "This plate is already inside the lot");
    public static readonly ErrorDetails NotInside = new("404", "No open session for this plate");

    // Admin/spot-management error codes
    public static readonly ErrorDetails Unauthorized = new("401", "Invalid or missing admin password");
    public static readonly ErrorDetails SpotNotFound = new("404", "Spot not found");
    public static readonly ErrorDetails SpotOccupied = new("409", "Spot is currently occupied");

    // Relocate error codes
    public static readonly ErrorDetails SourceSpotEmpty = new("404", "No active truck on the source spot");
    public static readonly ErrorDetails DestinationSpotInactive = new("409", "Destination spot is not active");
    public static readonly ErrorDetails DestinationSpotOccupied = new("409", "Destination spot is already occupied");
}

public class ParkingConfig
{
    public int TotalSpots { get; set; } = 20;
}

public class AdminConfig
{
    public string Password { get; set; } = string.Empty;
}
