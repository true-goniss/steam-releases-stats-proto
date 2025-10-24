using Microsoft.AspNetCore.Mvc;
using SteamParser.Models;
using SteamParser.Services;

namespace SteamParser.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class ParserController : ControllerBase
{
    private readonly IParserService _parserService;
    private readonly ILogger<ParserController> _logger;

    public ParserController(IParserService parserService, ILogger<ParserController> logger)
    {
        _parserService = parserService;
        _logger = logger;
    }

    [HttpPost("parse")]
    public async Task<ActionResult<ApiResponse<ParseResult>>> ParseGames([FromBody] ParseRequest request)
    {
        try
        {
            var result = await _parserService.ParseGamesAsync(request);
            return ApiResponse<ParseResult>.SuccessResponse(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Parse operation failed");
            return BadRequest(ApiResponse<ParseResult>.FailureResponse(ex.Message));
        }
    }

    [HttpGet("month/{year}-{month}")]
    public async Task<ActionResult<ApiResponse<ParseResult>>> ParseGamesByMonth(
        int year, 
        int month, 
        [FromQuery] string? platform = null, 
        [FromQuery] string? tag = null
    )
    {
        try
        {
            var result = await _parserService.ParseGamesByMonthAsync(year, month, platform, tag);
            return ApiResponse<ParseResult>.SuccessResponse(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Parse by month failed for {Year}-{Month}", year, month);
            return BadRequest(ApiResponse<ParseResult>.FailureResponse(ex.Message));
        }
    }

    [HttpPost("sync/start")]
    public async Task<ActionResult<ApiResponse<SyncResult>>> StartSync()
    {
        try
        {
            var result = await _parserService.StartSyncAsync();
            return ApiResponse<SyncResult>.SuccessResponse(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Start sync failed");
            return BadRequest(ApiResponse<SyncResult>.FailureResponse(ex.Message));
        }
    }

    [HttpPost("sync/stop")]
    public async Task<ActionResult<ApiResponse<SyncResult>>> StopSync()
    {
        try
        {
            var result = await _parserService.StopSyncAsync();
            return ApiResponse<SyncResult>.SuccessResponse(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Stop sync failed");
            return BadRequest(ApiResponse<SyncResult>.FailureResponse(ex.Message));
        }
    }

    [HttpGet("sync/status")]
    public ActionResult<ApiResponse<SyncStatus>> GetSyncStatus()
    {
        try
        {
            var status = _parserService.GetSyncStatus();
            return ApiResponse<SyncStatus>.SuccessResponse(status);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Get sync status failed");
            return BadRequest(ApiResponse<SyncStatus>.FailureResponse(ex.Message));
        }
    }

    [HttpGet("health")]
    public ActionResult<ApiResponse<string>> Health()
    {
        return ApiResponse<string>.SuccessResponse("Steam Parser Service is healthy");
    }
}