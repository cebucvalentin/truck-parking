using Microsoft.AspNetCore.SignalR.Client;

namespace ParkingApp.Web.Services;

/// <summary>
/// Maintains one SignalR connection to the API's parking hub for the whole
/// Web app and fans the "LotChanged" signal out to every open page.
/// </summary>
public class LotNotifier : IHostedService, IAsyncDisposable
{
    private readonly HubConnection _connection;
    private readonly ILogger<LotNotifier> _logger;
    private readonly CancellationTokenSource _stopping = new();

    public event Action? Changed;

    public LotNotifier(IConfiguration config, ILogger<LotNotifier> logger)
    {
        _logger = logger;
        var baseUrl = (config["Api:BaseUrl"] ?? "http://localhost:5001").TrimEnd('/');
        _connection = new HubConnectionBuilder()
            .WithUrl($"{baseUrl}/hubs/parking")
            .WithAutomaticReconnect()
            .Build();
        _connection.On("LotChanged", () => Changed?.Invoke());
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _ = ConnectWithRetryAsync(_stopping.Token);
        return Task.CompletedTask;
    }

    private async Task ConnectWithRetryAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await _connection.StartAsync(ct);
                _logger.LogInformation("Connected to parking hub.");
                return;
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Parking hub not reachable yet ({Message}); retrying in 5s.", ex.Message);
                try { await Task.Delay(TimeSpan.FromSeconds(5), ct); }
                catch (OperationCanceledException) { return; }
            }
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _stopping.Cancel();
        await _connection.StopAsync(cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        _stopping.Dispose();
        await _connection.DisposeAsync();
        GC.SuppressFinalize(this);
    }
}
