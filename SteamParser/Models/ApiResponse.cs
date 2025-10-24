namespace SteamParser.Models;

public class ApiResponse<T>
{
    public bool Success { get; set; }
    public T? Data { get; set; }
    public string? Error { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    public static ApiResponse<T> SuccessResponse(T data) => new() { Success = true, Data = data };
    public static ApiResponse<T> FailureResponse(string error) => new() { Success = false, Error = error };
}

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

public class GameData
{
    public string SteamAppId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DateTime ReleaseDate { get; set; }
    public List<string> Tags { get; set; } = new();
    public int FollowersCount { get; set; }
    public string StoreUrl { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string ShortDescription { get; set; } = string.Empty;
    public List<string> Platforms { get; set; } = new();
    public DataSource Source { get; set; }
    public DateTime DataCollectedAt { get; set; } = DateTime.UtcNow;
}

public enum DataSource
{
    SteamAPI,
    Cache
}

public class SteamParserConfig
{
    public int TimeoutSeconds { get; set; } = 30;
    public int MaxRetries { get; set; } = 3;
    public int DelayBetweenRequestsMs { get; set; } = 5200;
}

public class SyncResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class SyncStatus
{
    public bool IsRunning { get; set; }
    public DateTime? StartTime { get; set; }
}