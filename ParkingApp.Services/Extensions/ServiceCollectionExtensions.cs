using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ParkingApp.Models.Helpers;
using ParkingApp.Services.Interfaces;
using ParkingApp.Services.Repositories;
using ParkingApp.Services.Services;

namespace ParkingApp.Services.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers all parking-specific services with proper dependency injection scopes
    /// </summary>
    /// <param name="services">The service collection to extend</param>
    /// <param name="configuration">The configuration instance to access app settings</param>
    /// <returns>The modified service collection for method chaining</returns>
    public static IServiceCollection AddParkingServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Configure parking settings (total spot count)
        services.Configure<ParkingConfig>(configuration.GetSection("Parking"));

        // Configure the shared admin password used to gate spot-management writes
        services.Configure<AdminConfig>(configuration.GetSection("Admin"));

        // ============================================================================
        // SCOPED SERVICES - Per HTTP request lifetime
        // ============================================================================

        // Repositories - Data access layer
        services.AddScoped<IParkingRepository, ParkingRepository>();

        // Business Services - Application logic layer
        services.AddScoped<IParkingServices, ParkingServices>();

        return services;
    }
}
