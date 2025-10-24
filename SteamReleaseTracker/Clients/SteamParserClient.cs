using System.Text.Json;
using SteamReleaseTracker.Models;

namespace SteamReleaseTracker.Clients;

public interface ISteamParserClient
{
    Task<ApiResponse<ParseResult>> ParseGamesAsync(ParseRequest request);
    Task<ApiResponse<ParseResult>> ParseGamesByMonthAsync(int year, int month, string? platform = null, string? tag = null);
}

public class SteamParserClient : ISteamParserClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<SteamParserClient> _logger;

    public SteamParserClient(HttpClient httpClient, ILogger<SteamParserClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<ApiResponse<ParseResult>> ParseGamesAsync(ParseRequest request)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync("/api/v1/Parser/parse", request);
            var content = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Parser API returned {StatusCode}: {Content}", response.StatusCode, content);
                return ApiResponse<ParseResult>.FailureResponse($"Parser API error: {response.StatusCode}");
            }

            var apiResponse = JsonSerializer.Deserialize<ApiResponse<ParseResult>>(content, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            return apiResponse ?? ApiResponse<ParseResult>.FailureResponse("Failed to deserialize parser response");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to call parser API");
            return ApiResponse<ParseResult>.FailureResponse($"Parser communication failed: {ex.Message}");
        }
    }

    public async Task<ApiResponse<ParseResult>> ParseGamesByMonthAsync(int year, int month, string? platform = null, string? tag = null)
    {
        try
        {
            var url = $"/api/v1/Parser/month/{year}-{month}";
            if (!string.IsNullOrEmpty(platform) || !string.IsNullOrEmpty(tag))
            {
                var queryParams = new List<string>();
                if (!string.IsNullOrEmpty(platform)) queryParams.Add($"platform={platform}");
                if (!string.IsNullOrEmpty(tag)) queryParams.Add($"tag={tag}");
                url += "?" + string.Join("&", queryParams);
            }

            var response = await _httpClient.GetAsync(url);
            var content = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Parser API returned {StatusCode}: {Content}", response.StatusCode, content);
                return ApiResponse<ParseResult>.FailureResponse($"Parser API error: {response.StatusCode}");
            }

            var apiResponse = JsonSerializer.Deserialize<ApiResponse<ParseResult>>(content, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            return apiResponse ?? ApiResponse<ParseResult>.FailureResponse("Failed to deserialize parser response");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to call parser month API");
            return ApiResponse<ParseResult>.FailureResponse($"Parser communication failed: {ex.Message}");
        }
    }
}