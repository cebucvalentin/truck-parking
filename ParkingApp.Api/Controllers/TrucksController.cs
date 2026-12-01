using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using ParkingApp.Api.Filters;
using ParkingApp.Api.Hubs;
using ParkingApp.Models.DTOs;
using ParkingApp.Models.Helpers;
using ParkingApp.Services.Interfaces;

namespace ParkingApp.Api.Controllers;

/// <summary>
/// Controller for truck entry/exit events, posted by the plate-recognition camera
/// or by the manual entry screen when the camera is down
/// </summary>
[ApiController]
[Route("[controller]")]
public class TrucksController : ControllerBase
{
    private readonly IParkingServices _parkingServices;
    private readonly IHubContext<ParkingHub> _parkingHub;
    private readonly ILogger<TrucksController> _logger;

    public TrucksController(
        IParkingServices parkingServices,
        IHubContext<ParkingHub> parkingHub,
        ILogger<TrucksController> logger)
    {
        _parkingServices = parkingServices;
        _parkingHub = parkingHub;
        _logger = logger;
    }

    /// <summary>
    /// Maps a service error to the matching HTTP status code response
    /// </summary>
    private ActionResult ToErrorResult(ErrorDetails error) => error.Code switch
    {
        "404" => NotFound(error),
        "409" => Conflict(error),
        _ => BadRequest(error),
    };

    /// <summary>
    /// Registers a truck entering the lot and auto-assigns the lowest free spot
    /// </summary>
    /// <param name="model">The truck's plate number</param>
    /// <returns>The assigned spot number and entry time (UTC)</returns>
    [HttpPost("entry")]
    [EndpointSummary("Register a truck entry")]
    [EndpointDescription("Assigns the lowest free spot to the truck and records the entry time. Returns 409 when the lot is full or the plate is already inside.")]
    public async Task<ActionResult<APIResponse<EntryResultDTO?>>> RegisterEntry([FromBody] PlateRequestDTO model)
    {
        try
        {
            var result = await _parkingServices.RegisterEntryAsync(model);

            if (result.error != null)
            {
                return ToErrorResult(result.error);
            }

            await _parkingHub.Clients.All.SendAsync("LotChanged");
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[TrucksController.RegisterEntry] -> {Message}", ex.Message);
            return BadRequest(ErrorMessages.SomethingWentWrong);
        }
    }

    /// <summary>
    /// Registers a truck leaving the lot and closes its parking session
    /// </summary>
    /// <param name="model">The truck's plate number</param>
    /// <returns>The freed spot, entry/exit times (UTC), and total stay duration</returns>
    [HttpPost("exit")]
    [EndpointSummary("Register a truck exit")]
    [EndpointDescription("Closes the open parking session for the plate and returns the total time stayed. Returns 404 when the plate has no open session.")]
    public async Task<ActionResult<APIResponse<ExitResultDTO?>>> RegisterExit([FromBody] PlateRequestDTO model)
    {
        try
        {
            var result = await _parkingServices.RegisterExitAsync(model);

            if (result.error != null)
            {
                return ToErrorResult(result.error);
            }

            await _parkingHub.Clients.All.SendAsync("LotChanged");
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[TrucksController.RegisterExit] -> {Message}", ex.Message);
            return BadRequest(ErrorMessages.SomethingWentWrong);
        }
    }

    /// <summary>
    /// Moves an already-parked truck from its current spot to a different free, active spot
    /// </summary>
    /// <param name="model">The source and destination spot numbers</param>
    /// <returns>The truck's plate, previous spot, and new spot</returns>
    [HttpPut("relocate")]
    [RequireAdminPassword]
    [EndpointSummary("Relocate a parked truck")]
    [EndpointDescription("Moves the truck at the source spot to the destination spot without closing its session. Requires the admin password. Returns 404 when the source spot has no open session, 409 when the destination is occupied or inactive.")]
    public async Task<ActionResult<APIResponse<RelocateResultDTO?>>> Relocate([FromBody] RelocateRequestDTO model)
    {
        try
        {
            var result = await _parkingServices.RelocateAsync(model);

            if (result.error != null)
            {
                return ToErrorResult(result.error);
            }

            await _parkingHub.Clients.All.SendAsync("LotChanged");
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[TrucksController.Relocate] -> {Message}", ex.Message);
            return BadRequest(ErrorMessages.SomethingWentWrong);
        }
    }
}
