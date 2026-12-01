using System.Net.Http.Json;
using ParkingApp.Models.DTOs;
using ParkingApp.Models.Helpers;

namespace ParkingApp.Web.Services;

public record ApiCallResult<T>(T? Value, string? Error)
{
    public bool Success => Error is null;
}

public class ParkingApiClient(HttpClient http)
{
    public async Task<LotStateDTO?> GetLotAsync(CancellationToken ct = default)
    {
        var response = await http.GetFromJsonAsync<APIResponse<LotStateDTO>>("/Lot", ct);
        return response?.data;
    }

    public async Task<HistoryPageDTO?> GetHistoryAsync(string? plate, int offset, int postsPerPage, CancellationToken ct = default)
    {
        var url = $"/History?offset={offset}&postsPerPage={postsPerPage}";
        if (!string.IsNullOrWhiteSpace(plate))
        {
            url += $"&plate={Uri.EscapeDataString(plate)}";
        }

        var response = await http.GetFromJsonAsync<APIResponse<HistoryPageDTO>>(url, ct);
        return response?.data;
    }

    public Task<ApiCallResult<EntryResultDTO>> EnterAsync(string plate, string? country = null, int? spotNumber = null, CancellationToken ct = default) =>
        PostAsync<EntryResultDTO>("/Trucks/entry", plate, country, spotNumber, ct);

    public Task<ApiCallResult<ExitResultDTO>> ExitAsync(string plate, CancellationToken ct = default) =>
        PostAsync<ExitResultDTO>("/Trucks/exit", plate, null, null, ct);

    public async Task<ApiCallResult<List<AdminSpotDTO>>> GetSpotsAsync(CancellationToken ct = default)
    {
        try
        {
            var response = await http.GetFromJsonAsync<APIResponse<List<AdminSpotDTO>>>("/Spots", ct);
            return response?.data is { } data
                ? new ApiCallResult<List<AdminSpotDTO>>(data, null)
                : new ApiCallResult<List<AdminSpotDTO>>(null, "Unexpected empty response from the API.");
        }
        catch (HttpRequestException)
        {
            return new ApiCallResult<List<AdminSpotDTO>>(null, "Cannot reach the parking API. Is the backend running?");
        }
    }

    public Task<ApiCallResult<AdminSpotDTO>> AddSpotAsync(string adminPassword, CancellationToken ct = default) =>
        AdminSendAsync<AdminSpotDTO>(HttpMethod.Post, "/Spots", adminPassword, ct);

    public Task<ApiCallResult<bool>> RemoveSpotAsync(int number, string adminPassword, CancellationToken ct = default) =>
        AdminSendAsync<bool>(HttpMethod.Delete, $"/Spots/{number}", adminPassword, ct);

    public Task<ApiCallResult<bool>> RestoreSpotAsync(int number, string adminPassword, CancellationToken ct = default) =>
        AdminSendAsync<bool>(HttpMethod.Post, $"/Spots/{number}/restore", adminPassword, ct);

    public Task<ApiCallResult<RelocateResultDTO>> RelocateAsync(int sourceSpot, int destinationSpot, string adminPassword, CancellationToken ct = default) =>
        AdminSendAsync<RelocateResultDTO>(HttpMethod.Put, "/Trucks/relocate", adminPassword, ct,
            new RelocateRequestDTO { SourceSpotNumber = sourceSpot, DestinationSpotNumber = destinationSpot });

    private async Task<ApiCallResult<T>> AdminSendAsync<T>(HttpMethod method, string url, string adminPassword, CancellationToken ct, object? body = null)
    {
        try
        {
            var request = new HttpRequestMessage(method, url);
            request.Headers.Add("X-Admin-Password", adminPassword);
            if (body is not null)
            {
                request.Content = JsonContent.Create(body);
            }

            var response = await http.SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
            {
                var envelope = await response.Content.ReadFromJsonAsync<APIResponse<T>>(ct);
                return new ApiCallResult<T>(envelope!.data, null);
            }

            var error = await response.Content.ReadFromJsonAsync<ErrorDetails>(ct);
            return new ApiCallResult<T>(default, error?.Message ?? $"Request failed ({(int)response.StatusCode}).");
        }
        catch (HttpRequestException)
        {
            return new ApiCallResult<T>(default, "Cannot reach the parking API. Is the backend running?");
        }
    }

    private async Task<ApiCallResult<T>> PostAsync<T>(string url, string plate, string? country, int? spotNumber, CancellationToken ct) where T : class
    {
        try
        {
            var response = await http.PostAsJsonAsync(url, new PlateRequestDTO { Plate = plate, Country = country, SpotNumber = spotNumber }, ct);
            if (response.IsSuccessStatusCode)
            {
                var envelope = await response.Content.ReadFromJsonAsync<APIResponse<T>>(ct);
                return envelope?.data is { } data
                    ? new ApiCallResult<T>(data, null)
                    : new ApiCallResult<T>(null, "Unexpected empty response from the API.");
            }

            var error = await response.Content.ReadFromJsonAsync<ErrorDetails>(ct);
            return new ApiCallResult<T>(null, error?.Message ?? $"Request failed ({(int)response.StatusCode}).");
        }
        catch (HttpRequestException)
        {
            return new ApiCallResult<T>(null, "Cannot reach the parking API. Is the backend running?");
        }
    }
}
