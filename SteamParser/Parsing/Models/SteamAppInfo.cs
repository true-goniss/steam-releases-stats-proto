using System;
using System.Collections.Generic;

public class SteamAppInfo
{
    public string AppId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DateTime ReleaseDate { get; set; }
    public List<string> Tags { get; set; } = new List<string>();

    // steam не возвращает этой информации
    //public int FollowersCount { get; set; }

    public string StoreUrl { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string ShortDescription { get; set; } = string.Empty;
    public List<string> Platforms { get; set; } = new List<string>();
    public DateTime DataCollectedAt { get; set; } = DateTime.UtcNow;
}

public class SteamAppInfoResult
{
    public SteamAppInfo AppInfo { get; set; }
    public string OriginalJson { get; set; }
}