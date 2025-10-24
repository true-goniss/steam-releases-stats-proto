namespace SteamReleaseTracker.Models;

// Модели связи с сервисом SteamParser
public class ParseRequest
{
    public string? AppId { get; set; }
    public List<string>? AppIds { get; set; }
    public int Count { get; set; } = 10;
    public DataSource Source { get; set; } = DataSource.SteamAPI;
}

public class ParseResult
{
    public List<GameData> Games { get; set; } = new();
    public int TotalProcessed { get; set; }
    public int SuccessCount { get; set; }
    public int ErrorCount { get; set; }
    public TimeSpan Duration { get; set; }
}