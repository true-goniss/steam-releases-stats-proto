namespace SteamReleaseTracker.Models;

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
    SteamWeb
}