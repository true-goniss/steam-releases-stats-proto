using SteamReleaseTracker.Repositories;
using SteamReleaseTracker.Models;
using SteamReleaseTracker.Models.DTOs;

namespace SteamReleaseTracker.Services;

public interface IGameService
{
    Task<GamesResponse> GetGamesAsync(GamesQuery query);
    Task<CalendarResponse> GetCalendarAsync(string month);
}

public record GamesQuery(
    string? Month = null,
    string? Platform = null,
    string? Tag = null,
    int Page = 1,
    int PageSize = 50
);

public class GameService : IGameService
{
    private readonly IGameRepository _gameRepository;
    private readonly ILogger<GameService> _logger;

    public GameService(IGameRepository gameRepository, ILogger<GameService> logger)
    {
        _gameRepository = gameRepository;
        _logger = logger;
    }

    public async Task<GamesResponse> GetGamesAsync(GamesQuery query)
    {
        try
        {
            // фильтрация и пагинация выполняется в базе данных
            var result = await _gameRepository.GetByFilterAsync(
                query.Month,
                query.Platform,
                query.Tag,
                query.Page,
                query.PageSize
            );

            return new GamesResponse
            {
                Games = result.Games.Select(g => g.ToDto()).ToList(),
                TotalCount = result.TotalCount,
                Page = query.Page,
                PageSize = query.PageSize
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get games with query: {Query}", query);
            throw;
        }
    }

    public async Task<CalendarResponse> GetCalendarAsync(string month)
    {
        if (!DateTime.TryParse(month + "-01", out var monthDate))
            throw new ArgumentException("Invalid month format");

        var games = await _gameRepository.GetByMonthAsync(monthDate.Year, monthDate.Month);
        
        var dailyCounts = games
            .GroupBy(g => g.ReleaseDate.Date)
            .Select(g => new CalendarDay
            {
                Date = g.Key.ToString("yyyy-MM-dd"),
                Count = g.Count()
            })
            .OrderBy(d => d.Date)
            .ToList();

        return new CalendarResponse
        {
            Month = month,
            Days = dailyCounts,
            TotalGames = games.Count
        };
    }
}