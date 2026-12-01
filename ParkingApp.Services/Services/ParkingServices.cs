using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ParkingApp.Models.Contexts;
using ParkingApp.Models.DTOs;
using ParkingApp.Models.Helpers;
using ParkingApp.Models.Models;
using ParkingApp.Services.Interfaces;

namespace ParkingApp.Services.Services;

public class ParkingServices : IParkingServices
{
    private readonly IParkingRepository _parkingRepository;
    private readonly ParkingDbContext _parkingDbContext;
    private readonly ParkingConfig _parkingConfig;
    private readonly ILogger<ParkingServices> _logger;

    public ParkingServices(
        IParkingRepository parkingRepository,
        ParkingDbContext parkingDbContext,
        IOptions<ParkingConfig> parkingConfig,
        ILogger<ParkingServices> logger)
    {
        _parkingRepository = parkingRepository;
        _parkingDbContext = parkingDbContext;
        _parkingConfig = parkingConfig.Value;
        _logger = logger;
    }

    public static string NormalizePlate(string? plate) =>
        (plate ?? string.Empty).Replace(" ", "").Replace("-", "").Trim().ToUpperInvariant();

    public async Task<APIResponse<EntryResultDTO?>> RegisterEntryAsync(PlateRequestDTO model)
    {
        try
        {
            var plate = NormalizePlate(model.Plate);
            if (plate.Length == 0)
            {
                return new APIResponse<EntryResultDTO?> { error = ErrorMessages.InvalidPlate };
            }

            await using var transaction = await _parkingDbContext.Database.BeginTransactionAsync();

            var openSessions = await _parkingRepository.GetOpenSessionsAsync();

            if (openSessions.Any(s => s.PlateNumber == plate))
            {
                return new APIResponse<EntryResultDTO?> { error = ErrorMessages.AlreadyInside };
            }

            var taken = openSessions.Select(s => s.SpotNumber).ToHashSet();
            var activeSpots = await _parkingRepository.GetActiveSpotsAsync();
            var activeNumbers = activeSpots.Select(s => s.Number).ToHashSet();

            int spot;
            int? requestedSpotNumber = null;
            string? reassignmentReason = null;
            if (model.SpotNumber is { } requested)
            {
                if (activeNumbers.Contains(requested) && !taken.Contains(requested))
                {
                    spot = requested;
                }
                else
                {
                    // Requested spot is unavailable: fall back to auto-assign instead of
                    // rejecting outright, and report the reassignment so the caller can
                    // tell the user — see manual-spot-selection design.md decision 4.
                    spot = activeSpots
                        .Select(s => s.Number)
                        .FirstOrDefault(n => !taken.Contains(n));
                    if (spot == 0)
                    {
                        return new APIResponse<EntryResultDTO?> { error = ErrorMessages.LotFull };
                    }

                    requestedSpotNumber = requested;
                    reassignmentReason = !activeNumbers.Contains(requested)
                        ? "Requested spot is not active"
                        : "Requested spot is already occupied";
                }
            }
            else
            {
                spot = activeSpots
                    .Select(s => s.Number)
                    .FirstOrDefault(n => !taken.Contains(n));
                if (spot == 0)
                {
                    return new APIResponse<EntryResultDTO?> { error = ErrorMessages.LotFull };
                }
            }

            var country = string.IsNullOrWhiteSpace(model.Country) ? ParkingSession.UnknownCountry : model.Country.Trim();

            var session = new ParkingSession
            {
                PlateNumber = plate,
                SpotNumber = spot,
                EntryTimeUtc = DateTime.UtcNow,
                Country = country,
            };

            var newId = await _parkingRepository.AddSessionAsync(session);
            if (newId == null)
            {
                return new APIResponse<EntryResultDTO?> { error = ErrorMessages.SomethingWentWrong };
            }

            await transaction.CommitAsync();

            return new APIResponse<EntryResultDTO?>
            {
                data = new EntryResultDTO
                {
                    Plate = session.PlateNumber,
                    SpotNumber = session.SpotNumber,
                    EntryTimeUtc = session.EntryTimeUtc,
                    Country = session.Country,
                    RequestedSpotNumber = requestedSpotNumber,
                    ReassignmentReason = reassignmentReason,
                },
            };
        }
        catch (Exception ex)
        {
            _logger.LogError("[ParkingServices.RegisterEntryAsync] -> {Message}", ex.Message);
            return new APIResponse<EntryResultDTO?> { error = ErrorMessages.SomethingWentWrong };
        }
    }

    public async Task<APIResponse<ExitResultDTO?>> RegisterExitAsync(PlateRequestDTO model)
    {
        try
        {
            var plate = NormalizePlate(model.Plate);
            if (plate.Length == 0)
            {
                return new APIResponse<ExitResultDTO?> { error = ErrorMessages.InvalidPlate };
            }

            var session = await _parkingRepository.GetOpenSessionByPlateAsync(plate);
            if (session == null)
            {
                return new APIResponse<ExitResultDTO?> { error = ErrorMessages.NotInside };
            }

            session.ExitTimeUtc = DateTime.UtcNow;
            await _parkingRepository.SaveSessionChangesAsync();

            return new APIResponse<ExitResultDTO?>
            {
                data = new ExitResultDTO
                {
                    Plate = session.PlateNumber,
                    SpotNumber = session.SpotNumber,
                    Country = session.Country,
                    EntryTimeUtc = session.EntryTimeUtc,
                    ExitTimeUtc = session.ExitTimeUtc.Value,
                    Duration = session.ExitTimeUtc.Value - session.EntryTimeUtc,
                },
            };
        }
        catch (Exception ex)
        {
            _logger.LogError("[ParkingServices.RegisterExitAsync] -> {Message}", ex.Message);
            return new APIResponse<ExitResultDTO?> { error = ErrorMessages.SomethingWentWrong };
        }
    }

    public async Task<APIResponse<RelocateResultDTO?>> RelocateAsync(RelocateRequestDTO model)
    {
        try
        {
            await using var transaction = await _parkingDbContext.Database.BeginTransactionAsync();

            var session = await _parkingRepository.GetOpenSessionBySpotAsync(model.SourceSpotNumber);
            if (session == null)
            {
                return new APIResponse<RelocateResultDTO?> { error = ErrorMessages.SourceSpotEmpty };
            }

            var activeSpots = await _parkingRepository.GetActiveSpotsAsync();
            if (activeSpots.All(s => s.Number != model.DestinationSpotNumber))
            {
                return new APIResponse<RelocateResultDTO?> { error = ErrorMessages.DestinationSpotInactive };
            }

            var destinationOccupied = await _parkingRepository.GetOpenSessionBySpotAsync(model.DestinationSpotNumber);
            if (destinationOccupied != null)
            {
                return new APIResponse<RelocateResultDTO?> { error = ErrorMessages.DestinationSpotOccupied };
            }

            var previousSpot = session.SpotNumber;
            session.SpotNumber = model.DestinationSpotNumber;
            await _parkingRepository.SaveSessionChangesAsync();

            await transaction.CommitAsync();

            return new APIResponse<RelocateResultDTO?>
            {
                data = new RelocateResultDTO
                {
                    Plate = session.PlateNumber,
                    PreviousSpotNumber = previousSpot,
                    SpotNumber = session.SpotNumber,
                },
            };
        }
        catch (Exception ex)
        {
            _logger.LogError("[ParkingServices.RelocateAsync] -> {Message}", ex.Message);
            return new APIResponse<RelocateResultDTO?> { error = ErrorMessages.SomethingWentWrong };
        }
    }

    public async Task<APIResponse<LotStateDTO?>> GetLotStateAsync()
    {
        try
        {
            var openSessions = await _parkingRepository.GetOpenSessionsAsync();
            var openBySpot = openSessions.ToDictionary(s => s.SpotNumber);

            var activeSpots = await _parkingRepository.GetActiveSpotsAsync();

            var spots = activeSpots
                .Select(spot => openBySpot.TryGetValue(spot.Number, out var s)
                    ? new SpotDTO { Number = spot.Number, IsOccupied = true, Plate = s.PlateNumber, Country = s.Country, EntryTimeUtc = s.EntryTimeUtc }
                    : new SpotDTO { Number = spot.Number, IsOccupied = false })
                .ToList();

            return new APIResponse<LotStateDTO?>
            {
                data = new LotStateDTO
                {
                    TotalSpots = activeSpots.Count,
                    OccupiedSpots = openBySpot.Count,
                    FreeSpots = spots.Count(s => !s.IsOccupied),
                    Spots = spots,
                },
            };
        }
        catch (Exception ex)
        {
            _logger.LogError("[ParkingServices.GetLotStateAsync] -> {Message}", ex.Message);
            return new APIResponse<LotStateDTO?> { error = ErrorMessages.SomethingWentWrong };
        }
    }

    public async Task<APIResponse<List<AdminSpotDTO>?>> GetAllSpotsAsync()
    {
        try
        {
            var spots = await _parkingRepository.GetAllSpotsAsync();
            var openSessions = await _parkingRepository.GetOpenSessionsAsync();
            var openBySpot = openSessions.ToDictionary(s => s.SpotNumber);

            var result = spots
                .Select(spot => openBySpot.TryGetValue(spot.Number, out var s)
                    ? new AdminSpotDTO { Number = spot.Number, IsActive = spot.IsActive, IsOccupied = true, Plate = s.PlateNumber, Country = s.Country, EntryTimeUtc = s.EntryTimeUtc }
                    : new AdminSpotDTO { Number = spot.Number, IsActive = spot.IsActive, IsOccupied = false })
                .ToList();

            return new APIResponse<List<AdminSpotDTO>?> { data = result };
        }
        catch (Exception ex)
        {
            _logger.LogError("[ParkingServices.GetAllSpotsAsync] -> {Message}", ex.Message);
            return new APIResponse<List<AdminSpotDTO>?> { error = ErrorMessages.SomethingWentWrong };
        }
    }

    public async Task<APIResponse<AdminSpotDTO?>> AddSpotAsync()
    {
        try
        {
            var highest = await _parkingRepository.GetHighestSpotNumberAsync();
            var spot = await _parkingRepository.AddSpotAsync(highest + 1);

            return new APIResponse<AdminSpotDTO?>
            {
                data = new AdminSpotDTO { Number = spot.Number, IsActive = spot.IsActive, IsOccupied = false },
            };
        }
        catch (Exception ex)
        {
            _logger.LogError("[ParkingServices.AddSpotAsync] -> {Message}", ex.Message);
            return new APIResponse<AdminSpotDTO?> { error = ErrorMessages.SomethingWentWrong };
        }
    }

    public async Task<APIResponse<bool>> RemoveSpotAsync(int number)
    {
        try
        {
            var spot = await _parkingRepository.GetSpotByNumberAsync(number);
            if (spot == null)
            {
                return new APIResponse<bool> { error = ErrorMessages.SpotNotFound };
            }

            if (await _parkingRepository.IsSpotOccupiedAsync(number))
            {
                return new APIResponse<bool> { error = ErrorMessages.SpotOccupied };
            }

            await _parkingRepository.SetSpotActiveAsync(number, false);
            return new APIResponse<bool> { data = true };
        }
        catch (Exception ex)
        {
            _logger.LogError("[ParkingServices.RemoveSpotAsync] -> {Message}", ex.Message);
            return new APIResponse<bool> { error = ErrorMessages.SomethingWentWrong };
        }
    }

    public async Task<APIResponse<bool>> RestoreSpotAsync(int number)
    {
        try
        {
            var spot = await _parkingRepository.GetSpotByNumberAsync(number);
            if (spot == null)
            {
                return new APIResponse<bool> { error = ErrorMessages.SpotNotFound };
            }

            await _parkingRepository.SetSpotActiveAsync(number, true);
            return new APIResponse<bool> { data = true };
        }
        catch (Exception ex)
        {
            _logger.LogError("[ParkingServices.RestoreSpotAsync] -> {Message}", ex.Message);
            return new APIResponse<bool> { error = ErrorMessages.SomethingWentWrong };
        }
    }

    public async Task<APIResponse<HistoryPageDTO?>> GetHistoryAsync(string? plate, int? offset = null, int? postsPerPage = null)
    {
        try
        {
            var pageOffset = offset ?? 0;
            var pageSize = postsPerPage ?? 25;

            if (pageOffset < 0)
            {
                _logger.LogWarning("[ParkingServices.GetHistoryAsync] -> Invalid offset: {Offset}", pageOffset);
                return new APIResponse<HistoryPageDTO?> { error = ErrorMessages.BadRequest };
            }

            if (pageSize <= 0 || pageSize > 99)
            {
                _logger.LogWarning("[ParkingServices.GetHistoryAsync] -> Invalid postsPerPage: {PostsPerPage}. Must be between 1 and 99.", pageSize);
                return new APIResponse<HistoryPageDTO?> { error = ErrorMessages.BadRequest };
            }

            var filter = NormalizePlate(plate);
            var (sessions, totalCount) = await _parkingRepository.GetSessionsPagedAsync(
                filter.Length > 0 ? filter : null, pageOffset, pageSize);

            var rows = sessions
                .Select(s => new HistoryEntryDTO
                {
                    Id = s.Id,
                    Plate = s.PlateNumber,
                    SpotNumber = s.SpotNumber,
                    Country = s.Country,
                    EntryTimeUtc = s.EntryTimeUtc,
                    ExitTimeUtc = s.ExitTimeUtc,
                    Duration = s.ExitTimeUtc - s.EntryTimeUtc,
                })
                .ToList();

            HistorySummaryDTO? summary = null;
            if (filter.Length > 0)
            {
                var exactMatches = await _parkingRepository.GetSessionsByExactPlateAsync(filter);
                if (exactMatches.Count > 0)
                {
                    var completedDuration = exactMatches
                        .Where(s => s.ExitTimeUtc != null)
                        .Aggregate(TimeSpan.Zero, (acc, s) => acc + (s.ExitTimeUtc!.Value - s.EntryTimeUtc));
                    var openSession = exactMatches.FirstOrDefault(s => s.ExitTimeUtc == null);

                    summary = new HistorySummaryDTO
                    {
                        Plate = filter,
                        SessionCount = exactMatches.Count,
                        CompletedDuration = completedDuration,
                        OpenSessionEntryTimeUtc = openSession?.EntryTimeUtc,
                    };
                }
            }

            return new APIResponse<HistoryPageDTO?>
            {
                data = new HistoryPageDTO
                {
                    Items = rows,
                    Pagination = new PaginationInfo
                    {
                        MaxPages = (int)Math.Ceiling((double)totalCount / pageSize),
                        TotalCount = totalCount,
                    },
                    Summary = summary,
                },
            };
        }
        catch (Exception ex)
        {
            _logger.LogError("[ParkingServices.GetHistoryAsync] -> {Message}", ex.Message);
            return new APIResponse<HistoryPageDTO?> { error = ErrorMessages.SomethingWentWrong };
        }
    }

    public async Task<APIResponse<string?>> GetHistoryExportAsync(string? plate, DateTime? fromUtc, DateTime? toUtc)
    {
        try
        {
            if (fromUtc.HasValue && toUtc.HasValue && fromUtc.Value > toUtc.Value)
            {
                _logger.LogWarning("[ParkingServices.GetHistoryExportAsync] -> Invalid range: {From} > {To}", fromUtc, toUtc);
                return new APIResponse<string?> { error = ErrorMessages.BadRequest };
            }

            var filter = NormalizePlate(plate);
            var sessions = await _parkingRepository.GetSessionsForExportAsync(
                filter.Length > 0 ? filter : null, fromUtc, toUtc);

            var openByPlate = sessions
                .Where(s => s.ExitTimeUtc == null)
                .OrderBy(s => s.EntryTimeUtc)
                .ToList();

            // Grouped in first-appearance order (i.e. most-recent-exit-first
            // across plates) so output ordering is deterministic.
            var closedByPlate = sessions
                .Where(s => s.ExitTimeUtc != null)
                .OrderByDescending(s => s.ExitTimeUtc)
                .GroupBy(s => s.PlateNumber)
                .ToList();

            var plateSessions = new Dictionary<string, List<ParkingSession>>();

            void AddPlateSession(ParkingSession session)
            {
                if (!plateSessions.TryGetValue(session.PlateNumber, out var list))
                {
                    list = [];
                    plateSessions[session.PlateNumber] = list;
                }
                list.Add(session);
            }

            var closedPlates = closedByPlate.Select(g => g.Key).ToHashSet();
            var rows = new List<string[]>();

            foreach (var open in openByPlate)
            {
                rows.Add(FormatRow(open));
                AddPlateSession(open);

                if (!closedPlates.Contains(open.PlateNumber))
                {
                    // No closed sessions for this plate — total follows immediately.
                    rows.Add(FormatTotalRow(plateSessions[open.PlateNumber]));
                }
            }

            foreach (var group in closedByPlate)
            {
                foreach (var closed in group.OrderByDescending(s => s.ExitTimeUtc))
                {
                    rows.Add(FormatRow(closed));
                    AddPlateSession(closed);
                }

                rows.Add(FormatTotalRow(plateSessions[group.Key]));
            }

            var header = new[] { "Plate", "Spot", "Country", "Status", "Entered", "Left", "Stayed" };
            var csv = CsvWriter.Write(header, rows);

            return new APIResponse<string?> { data = csv };
        }
        catch (Exception ex)
        {
            _logger.LogError("[ParkingServices.GetHistoryExportAsync] -> {Message}", ex.Message);
            return new APIResponse<string?> { error = ErrorMessages.SomethingWentWrong };
        }
    }

    private static string[] FormatRow(ParkingSession session)
    {
        var isOpen = session.ExitTimeUtc == null;
        return
        [
            session.PlateNumber,
            session.SpotNumber.ToString(),
            session.Country,
            isOpen ? "Inside" : "Left",
            TimeFormat.Local(session.EntryTimeUtc),
            isOpen ? "" : TimeFormat.Local(session.ExitTimeUtc!.Value),
            TimeFormat.Duration(isOpen ? DateTime.UtcNow - session.EntryTimeUtc : session.ExitTimeUtc!.Value - session.EntryTimeUtc),
        ];
    }

    private static string[] FormatTotalRow(List<ParkingSession> sessions)
    {
        var total = sessions.Aggregate(TimeSpan.Zero, (acc, s) =>
            acc + ((s.ExitTimeUtc ?? DateTime.UtcNow) - s.EntryTimeUtc));

        return
        [
            sessions[0].PlateNumber,
            "",
            "",
            "TOTAL",
            "",
            "",
            TimeFormat.Duration(total),
        ];
    }
}
