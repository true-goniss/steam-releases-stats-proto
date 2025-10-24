using SteamReleaseTracker.Repositories;
using SteamReleaseTracker.Models.DTOs;

namespace SteamReleaseTracker.Services;

public interface IAnalyticsService
{
    Task<List<GenreAnalytics>> GetGenreAnalyticsAsync();
    Task<List<DynamicsResponse>> GetDynamicsAsync(int months = 3);
    Task StoreGenreAnalyticsAsync();
    Task StoreDynamicsAsync();
}

public class AnalyticsService : IAnalyticsService
{
    private readonly IGameRepository _gameRepository;
    private readonly IAnalyticsRepository _analyticsRepository;
    private readonly ILogger<AnalyticsService> _logger;

    public AnalyticsService(
        IGameRepository gameRepository, 
        IAnalyticsRepository analyticsRepository,
        ILogger<AnalyticsService> logger)
    {
        _gameRepository = gameRepository;
        _analyticsRepository = analyticsRepository;
        _logger = logger;
    }

    public async Task<List<GenreAnalytics>> GetGenreAnalyticsAsync()
    {
        var games = await _gameRepository.GetAllAsync();
        
        var genreStats = games
            .SelectMany(g => g.Tags.Select(tag => new { Tag = tag, g.FollowersCount }))
            .GroupBy(x => x.Tag)
            .Select(g => new GenreAnalytics
            {
                Genre = g.Key,
                Games = g.Count(),
                AvgFollowers = g.Average(x => x.FollowersCount)
            })
            .OrderByDescending(g => g.Games)
            .Take(10)
            .ToList();

        return genreStats;
    }

    public async Task<List<DynamicsResponse>> GetDynamicsAsync(int months = 3)
    {
        var result = new List<DynamicsResponse>();
        var currentDate = DateTime.UtcNow;

        for (int i = 0; i < months; i++)
        {
            var monthDate = currentDate.AddMonths(-i);
            var games = await _gameRepository.GetByMonthAsync(monthDate.Year, monthDate.Month);

            var genreStats = games
                .SelectMany(g => g.Tags.Select(tag => new { Tag = tag, g.FollowersCount }))
                .GroupBy(x => x.Tag)
                .Select(g => new GenreAnalytics
                {
                    Genre = g.Key,
                    Games = g.Count(),
                    AvgFollowers = g.Average(x => x.FollowersCount)
                })
                .OrderByDescending(g => g.Games)
                .Take(5)
                .ToList();

            result.Add(new DynamicsResponse
            {
                Month = monthDate.ToString("yyyy-MM"),
                Genres = genreStats
            });
        }

        return result.OrderBy(r => r.Month).ToList();
    }

    public async Task StoreGenreAnalyticsAsync()
    {
        try
        {
            var genreStats = await GetGenreAnalyticsAsync();
            await _analyticsRepository.StoreGenreAnalyticsAsync(genreStats, DateTime.UtcNow);
            _logger.LogInformation("Genre analytics stored successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to store genre analytics");
            throw;
        }
    }

    public async Task StoreDynamicsAsync()
    {
        try
        {
            var dynamics = await GetDynamicsAsync();
            await _analyticsRepository.StoreDynamicsAsync(dynamics, DateTime.UtcNow);
            _logger.LogInformation("Dynamics analytics stored successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to store dynamics analytics");
            throw;
        }
    }
}