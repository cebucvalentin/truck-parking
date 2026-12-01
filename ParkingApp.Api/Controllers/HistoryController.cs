using Microsoft.AspNetCore.Mvc;
using ParkingApp.Models.DTOs;
using ParkingApp.Models.Helpers;
using ParkingApp.Services.Interfaces;

namespace ParkingApp.Api.Controllers;

/// <summary>
/// Controller exposing completed parking sessions
/// </summary>
[ApiController]
[Route("[controller]")]
public class HistoryController : ControllerBase
{
    private readonly IParkingServices _parkingServices;
    private readonly ILogger<HistoryController> _logger;

    public HistoryController(IParkingServices parkingServices, ILogger<HistoryController> logger)
    {
        _parkingServices = parkingServices;
        _logger = logger;
    }

    /// <summary>
    /// Gets a page of parking sessions: trucks still inside first, then completed stays newest first
    /// </summary>
    /// <param name="plate">Optional plate filter (partial match)</param>
    /// <param name="offset">Number of records to skip (optional, default 0)</param>
    /// <param name="postsPerPage">Number of records per page (optional, default 25, max 99)</param>
    /// <returns>A page of stays plus pagination info (max pages, total count)</returns>
    [HttpGet]
    [EndpointSummary("Get parking history")]
    [EndpointDescription("Returns a paginated list of parking sessions with trucks still inside listed first (exit time null), then completed stays newest first. Optionally filtered by plate. Supports offset/postsPerPage query params (default 25 per page, max 99).")]
    public async Task<ActionResult<APIResponse<HistoryPageDTO?>>> GetHistory(
        [FromQuery] string? plate,
        [FromQuery] int? offset,
        [FromQuery] int? postsPerPage)
    {
        try
        {
            var result = await _parkingServices.GetHistoryAsync(plate, offset, postsPerPage);

            if (result.error != null)
            {
                return BadRequest(result.error);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[HistoryController.GetHistory] -> {Message}", ex.Message);
            return BadRequest(ErrorMessages.SomethingWentWrong);
        }
    }

    /// <summary>
    /// Exports parking history as a CSV file
    /// </summary>
    /// <param name="plate">Optional plate filter (partial match)</param>
    /// <param name="from">Optional range start (sessions with entry time on or after this are included)</param>
    /// <param name="to">Optional range end (sessions with entry time on or before this are included)</param>
    /// <returns>A CSV file of matching sessions, grouped by plate with per-plate totals</returns>
    [HttpGet("export")]
    [EndpointSummary("Export parking history as CSV")]
    [EndpointDescription("Returns parking sessions as a downloadable CSV, filtered by optional plate and entry-time date range. Open sessions are included with elapsed time as of export. Each plate present gets a TOTAL row summing its included sessions.")]
    public async Task<IActionResult> ExportHistory(
        [FromQuery] string? plate,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to)
    {
        try
        {
            var result = await _parkingServices.GetHistoryExportAsync(plate, from, to);

            if (result.error != null)
            {
                return BadRequest(result.error);
            }

            var bytes = System.Text.Encoding.UTF8.GetBytes(result.data ?? "");
            return File(bytes, "text/csv", $"history-export-{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[HistoryController.ExportHistory] -> {Message}", ex.Message);
            return BadRequest(ErrorMessages.SomethingWentWrong);
        }
    }
}
