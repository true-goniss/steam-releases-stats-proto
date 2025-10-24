using Microsoft.AspNetCore.Mvc;
using SteamReleaseTracker.Models;
using SteamReleaseTracker.Models.DTOs;
using SteamReleaseTracker.Services;

namespace SteamReleaseTracker.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class GamesController : ControllerBase
{
    private readonly IGameService _gameService;
    private readonly ILogger<GamesController> _logger;

    public GamesController(IGameService gameService, ILogger<GamesController> logger)
    {
        _gameService = gameService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<GamesResponse>>> GetGames([FromQuery] GamesQuery query)
    {
        try
        {
            var games = await _gameService.GetGamesAsync(query);
            return ApiResponse<GamesResponse>.SuccessResponse(games);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get games");
            return BadRequest(ApiResponse<GamesResponse>.FailureResponse(ex.Message));
        }
    }

    [HttpGet("calendar")]
    public async Task<ActionResult<ApiResponse<CalendarResponse>>> GetCalendar([FromQuery] string month)
    {
        try
        {
            var calendar = await _gameService.GetCalendarAsync(month);
            return ApiResponse<CalendarResponse>.SuccessResponse(calendar);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get calendar for {Month}", month);
            return BadRequest(ApiResponse<CalendarResponse>.FailureResponse(ex.Message));
        }
    }
}