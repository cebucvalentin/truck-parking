using Microsoft.AspNetCore.Mvc;
using ParkingApp.Api.Filters;
using ParkingApp.Models.DTOs;
using ParkingApp.Models.Helpers;
using ParkingApp.Services.Interfaces;

namespace ParkingApp.Api.Controllers;

/// <summary>
/// Controller for administering the parking spot registry: listing, adding,
/// removing, and restoring individual spots. Write actions require the
/// shared admin password (X-Admin-Password header); listing does not.
/// </summary>
[ApiController]
[Route("[controller]")]
public class SpotsController : ControllerBase
{
    private readonly IParkingServices _parkingServices;
    private readonly ILogger<SpotsController> _logger;

    public SpotsController(IParkingServices parkingServices, ILogger<SpotsController> logger)
    {
        _parkingServices = parkingServices;
        _logger = logger;
    }

    private ActionResult ToErrorResult(ErrorDetails error) => error.Code switch
    {
        "401" => Unauthorized(error),
        "404" => NotFound(error),
        "409" => Conflict(error),
        _ => BadRequest(error),
    };

    /// <summary>
    /// Lists all spots, including inactive (removed) ones, with current occupancy
    /// </summary>
    /// <returns>Every spot on record, its active status, and whether it's currently occupied</returns>
    [HttpGet]
    [EndpointSummary("List all spots")]
    [EndpointDescription("Returns every spot on record, including inactive (removed) ones, with active status and current occupancy. No admin password required.")]
    public async Task<ActionResult<APIResponse<List<AdminSpotDTO>?>>> GetAllSpots()
    {
        try
        {
            var result = await _parkingServices.GetAllSpotsAsync();

            if (result.error != null)
            {
                return BadRequest(result.error);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[SpotsController.GetAllSpots] -> {Message}", ex.Message);
            return BadRequest(ErrorMessages.SomethingWentWrong);
        }
    }

    /// <summary>
    /// Adds a new spot, assigned the next unused number
    /// </summary>
    /// <returns>The newly created spot</returns>
    [HttpPost]
    [RequireAdminPassword]
    [EndpointSummary("Add a spot")]
    [EndpointDescription("Creates a new active spot numbered one greater than the highest number ever assigned. Requires the admin password.")]
    public async Task<ActionResult<APIResponse<AdminSpotDTO?>>> AddSpot()
    {
        try
        {
            var result = await _parkingServices.AddSpotAsync();

            if (result.error != null)
            {
                return ToErrorResult(result.error);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[SpotsController.AddSpot] -> {Message}", ex.Message);
            return BadRequest(ErrorMessages.SomethingWentWrong);
        }
    }

    /// <summary>
    /// Removes (soft-deletes) an active spot
    /// </summary>
    /// <param name="number">The spot number to remove</param>
    [HttpDelete("{number:int}")]
    [RequireAdminPassword]
    [EndpointSummary("Remove a spot")]
    [EndpointDescription("Soft-deletes the spot (sets it inactive). Returns 409 if the spot is currently occupied, 404 if it doesn't exist. Requires the admin password.")]
    public async Task<ActionResult<APIResponse<bool>>> RemoveSpot([FromRoute] int number)
    {
        try
        {
            var result = await _parkingServices.RemoveSpotAsync(number);

            if (result.error != null)
            {
                return ToErrorResult(result.error);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[SpotsController.RemoveSpot] -> {Message}", ex.Message);
            return BadRequest(ErrorMessages.SomethingWentWrong);
        }
    }

    /// <summary>
    /// Restores a previously removed (inactive) spot
    /// </summary>
    /// <param name="number">The spot number to restore</param>
    [HttpPost("{number:int}/restore")]
    [RequireAdminPassword]
    [EndpointSummary("Restore a spot")]
    [EndpointDescription("Reactivates a previously removed spot. Returns 404 if the spot doesn't exist. Requires the admin password.")]
    public async Task<ActionResult<APIResponse<bool>>> RestoreSpot([FromRoute] int number)
    {
        try
        {
            var result = await _parkingServices.RestoreSpotAsync(number);

            if (result.error != null)
            {
                return ToErrorResult(result.error);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[SpotsController.RestoreSpot] -> {Message}", ex.Message);
            return BadRequest(ErrorMessages.SomethingWentWrong);
        }
    }
}
