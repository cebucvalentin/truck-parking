namespace ParkingApp.Models.Helpers;

public class APIResponse<T>
{
    public T? data { get; set; }
    public ErrorDetails? error { get; set; }
}
