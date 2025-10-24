namespace SteamReleaseTracker.Models.DTOs;

public class GameDto
{
    public string? Id { get; set; }
    public string SteamAppId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DateTime ReleaseDate { get; set; }
    public List<string> Tags { get; set; } = new();
    public List<string> Platforms { get; set; } = new();
    public int FollowersCount { get; set; }
    public string StoreUrl { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string ShortDescription { get; set; } = string.Empty;
    public string Source { get; set; } = "unknown";
}

public class CalendarResponse
{
    public string Month { get; set; } = string.Empty;
    public List<CalendarDay> Days { get; set; } = new();
    public int TotalGames { get; set; }
}

public class CalendarDay
{
    public string Date { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class GenreAnalytics
{
    public string Genre { get; set; } = string.Empty;
    public int Games { get; set; }
    public double AvgFollowers { get; set; }
}

public class DynamicsResponse
{
    public string Month { get; set; } = string.Empty;
    public List<GenreAnalytics> Genres { get; set; } = new();
}

// Game to GameDto
public static class GameExtensions
{
    public static GameDto ToDto(this Game game)
    {
        return new GameDto
        {
            Id = game.Id,
            SteamAppId = game.SteamAppId,
            Name = game.Name,
            ReleaseDate = game.ReleaseDate,
            Tags = game.Tags,
            Platforms = game.Platforms,
            FollowersCount = game.FollowersCount,
            StoreUrl = game.StoreUrl,
            ImageUrl = game.ImageUrl,
            ShortDescription = game.ShortDescription,
            Source = game.Source
        };
    }
}

public class GamesResponse
{
    public List<GameDto> Games { get; set; } = new();
    public long TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
}