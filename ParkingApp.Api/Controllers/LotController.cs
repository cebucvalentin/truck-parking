using Microsoft.AspNetCore.Mvc;
using ParkingApp.Models.DTOs;
using ParkingApp.Models.Helpers;
using ParkingApp.Services.Interfaces;

namespace ParkingApp.Api.Controllers;

/// <summary>
/// Controller exposing the live state of the parking lot
/// </summary>
[ApiController]
[Route("[controller]")]
public class LotController : ControllerBase
{
    private readonly IParkingServices _parkingServices;
    private readonly ILogger<LotController> _logger;

    public LotController(IParkingServices parkingServices, ILogger<LotController> logger)
    {
        _parkingServices = parkingServices;
        _logger = logger;
    }

    /// <summary>
    /// Gets the current lot state: totals plus per-spot occupancy
    /// </summary>
    /// <returns>Total/occupied/free counts and the status of every spot</returns>
    [HttpGet]
    [EndpointSummary("Get the current lot state")]
    [EndpointDescription("Returns total, occupied, and free spot counts plus the per-spot status (plate and entry time for occupied spots).")]
    public async Task<ActionResult<APIResponse<LotStateDTO?>>> GetLotState()
    {
        try
        {
            var result = await _parkingServices.GetLotStateAsync();

            if (result.error != null)
            {
                return BadRequest(result.error);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[LotController.GetLotState] -> {Message}", ex.Message);
            return BadRequest(ErrorMessages.SomethingWentWrong);
        }
    }
}
