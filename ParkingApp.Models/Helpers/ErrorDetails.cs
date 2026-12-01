namespace ParkingApp.Models.Helpers;

public class ErrorDetails
{
    public string Code { get; set; }
    public string Message { get; set; }

    public ErrorDetails(string code, string message)
    {
        Code = code;
        Message = message;
    }
}
