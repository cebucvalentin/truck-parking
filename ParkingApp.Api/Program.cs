using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using ParkingApp.Api.Hubs;
using ParkingApp.Models.Contexts;
using ParkingApp.Models.Helpers;
using ParkingApp.Models.Models;
using ParkingApp.Services.Extensions;

// ============================================================================
// PORNIRE AUTOMATĂ PROIECTE AUXILIARE (ParkingApp.Web & ParkingApp.Api)
// ============================================================================


var builder = WebApplication.CreateBuilder(args);

// Allow running as a Windows Service later (no-op when run from a console)
builder.Host.UseWindowsService();

// Ensure console logging is enabled
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.SetMinimumLevel(LogLevel.Information);

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        // Customize automatic model validation response format
        options.InvalidModelStateResponseFactory = context =>
            new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(ErrorMessages.BadRequest);
    });

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Info = new OpenApiInfo
        {
            Title = "Parking API",
            Version = "v1",
            Description = "API for tracking trucks in the parking lot: entry/exit events, live spot occupancy, and stay history"
        };

        return Task.CompletedTask;
    });
});

// ============================================================================
// DATABASE CONFIGURATION
// ============================================================================
var parkingDbConnectionString = builder.Configuration.GetConnectionString("Parking");
if (string.IsNullOrEmpty(parkingDbConnectionString))
{
    throw new InvalidOperationException("Parking connection string is required but not found. Please set ConnectionStrings:Parking in appsettings.json or environment variables.");
}

builder.Services.AddDbContext<ParkingDbContext>(options =>
    options.UseSqlite(parkingDbConnectionString));

// ============================================================================
// DEPENDENCY INJECTION CONFIGURATION
// ============================================================================
// Register parking services (repositories and business services)
builder.Services.AddParkingServices(builder.Configuration);
builder.Services.AddSignalR();

var app = builder.Build();

// Initialize database and apply migrations
using (var scope = app.Services.CreateScope())
{
    var parkingContext = scope.ServiceProvider.GetRequiredService<ParkingDbContext>();
    parkingContext.Database.Migrate();

    // One-time seed: on first run after introducing the ParkingSpot table,
    // populate it from the previously config-only spot count. No-op once
    // any spot rows exist, since spots are managed via the admin API after that.
    if (!parkingContext.Spots.Any())
    {
        var totalSpots = scope.ServiceProvider.GetRequiredService<IOptions<ParkingConfig>>().Value.TotalSpots;
        parkingContext.Spots.AddRange(
            Enumerable.Range(1, totalSpots).Select(n => new ParkingSpot { Number = n, IsActive = true }));
        parkingContext.SaveChanges();
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Parking API");
    });
}

app.MapControllers();
app.MapHub<ParkingHub>("/hubs/parking");

app.Run();

// ============================================================================
// METODĂ AJUTĂTOARE LANSARE PROIECTE
// ============================================================================
