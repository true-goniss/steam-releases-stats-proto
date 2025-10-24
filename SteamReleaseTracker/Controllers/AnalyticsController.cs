using Microsoft.AspNetCore.Mvc;
using SteamReleaseTracker.Models;
using SteamReleaseTracker.Models.DTOs;
using SteamReleaseTracker.Services;

namespace SteamReleaseTracker.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class AnalyticsController : ControllerBase
{
    private readonly IAnalyticsService _analyticsService;
    private readonly ILogger<AnalyticsController> _logger;

    public AnalyticsController(IAnalyticsService analyticsService, ILogger<AnalyticsController> logger)
    {
        _analyticsService = analyticsService;
        _logger = logger;
    }

    [HttpGet("genres")]
    public async Task<ActionResult<ApiResponse<List<GenreAnalytics>>>> GetGenreAnalytics()
    {
        try
        {
            var analytics = await _analyticsService.GetGenreAnalyticsAsync();
            return ApiResponse<List<GenreAnalytics>>.SuccessResponse(analytics);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get genre analytics");
            return BadRequest(ApiResponse<List<GenreAnalytics>>.FailureResponse(ex.Message));
        }
    }

    [HttpGet("dynamics")]
    public async Task<ActionResult<ApiResponse<List<DynamicsResponse>>>> GetDynamics([FromQuery] int months = 3)
    {
        try
        {
            var dynamics = await _analyticsService.GetDynamicsAsync(months);
            return ApiResponse<List<DynamicsResponse>>.SuccessResponse(dynamics);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get dynamics");
            return BadRequest(ApiResponse<List<DynamicsResponse>>.FailureResponse(ex.Message));
        }
    }

    [HttpPost("genres/update")]
    public async Task<ActionResult<ApiResponse<string>>> UpdateGenreAnalytics()
    {
        try
        {
            await _analyticsService.StoreGenreAnalyticsAsync();
            return ApiResponse<string>.SuccessResponse("Genre analytics updated successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update genre analytics");
            return BadRequest(ApiResponse<string>.FailureResponse(ex.Message));
        }
    }

    [HttpPost("dynamics/update")]
    public async Task<ActionResult<ApiResponse<string>>> UpdateDynamicsAnalytics()
    {
        try
        {
            await _analyticsService.StoreDynamicsAsync();
            return ApiResponse<string>.SuccessResponse("Dynamics analytics updated successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update dynamics analytics");
            return BadRequest(ApiResponse<string>.FailureResponse(ex.Message));
        }
    }
}