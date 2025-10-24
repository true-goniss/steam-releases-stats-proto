using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;

interface ISteamAppInfoParser
{
    SteamAppInfoResult ParseSingle(string jsonResponse);
}

public class SteamAppInfoParser : ISteamAppInfoParser
{
    // parses: json result from https://store.steampowered.com/api/appdetails?appids={appId}&cc=us&l=en
    // Returns a single SteamAppInfo (the first successful one found)
    public List<SteamAppInfoResult> Parse(string jsonResponse)
    {
        var steamApps = new List<SteamAppInfoResult>();
        var appInfoRes = ParseSingle(jsonResponse);

        if (appInfoRes != null)
        {
            steamApps.Add(appInfoRes);
        }

        return steamApps;
    }

    public SteamAppInfoResult ParseSingle(string jsonResponse)
    {
        try
        {
            JsonDocument document = JsonDocument.Parse(jsonResponse);
            JsonElement root = document.RootElement;

            foreach (var appProperty in root.EnumerateObject())
            {
                string appId = appProperty.Name;
                JsonElement appElement = appProperty.Value;

                if (appElement.TryGetProperty("success", out JsonElement successElement) &&
                    successElement.GetBoolean())
                {
                    if (appElement.TryGetProperty("data", out JsonElement dataElement))
                    {
                        var appInfo = ParseAppData(appId, dataElement);

                        // JSON for this single appid in exact Steam format
                        var singleAppJson = ExtractSingleAppJson(appId, appElement);

                        return new SteamAppInfoResult
                        {
                            AppInfo = appInfo,
                            OriginalJson = singleAppJson
                        };
                    }
                }
            }
        }
        catch (JsonException ex)
        {
            throw new ArgumentException("Invalid JSON format", nameof(jsonResponse), ex);
        }

        return null; // No app found
    }

    // Extracts JSON for a single appid in the exact format that Steam returns for single appid requests
    private string ExtractSingleAppJson(string appId, JsonElement appElement)
    {
        var stream = new System.IO.MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            writer.WritePropertyName(appId);

            appElement.WriteTo(writer);

            writer.WriteEndObject();
        }

        return System.Text.Encoding.UTF8.GetString(stream.ToArray());
    }

    private static SteamAppInfo ParseAppData(string appId, JsonElement dataElement)
    {
        var appInfo = new SteamAppInfo
        {
            AppId = appId,
            Name = dataElement.GetProperty("name").GetString() ?? string.Empty,
            ShortDescription = dataElement.GetProperty("short_description").GetString() ?? string.Empty,
            StoreUrl = $"https://store.steampowered.com/app/{appId}",
            DataCollectedAt = DateTime.UtcNow
        };

        if (dataElement.TryGetProperty("release_date", out JsonElement releaseDateElement))
        {
            if (releaseDateElement.TryGetProperty("date", out JsonElement dateElement))
            {
                string dateString = dateElement.GetString();
                if (!string.IsNullOrEmpty(dateString))
                {
                    int year = DateTime.Now.Year;
                    if (DateTime.TryParse(dateString, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsedDate))
                    {
                        year = parsedDate.Year;
                    }

                    DateTime? releaseDate = ParseUtils.ParseReleaseDate(dateString, year);
                    if (releaseDate.HasValue)
                    {
                        appInfo.ReleaseDate = releaseDate.Value;
                    }
                }
            }
        }

        if (dataElement.TryGetProperty("platforms", out JsonElement platformsElement))
        {
            if (platformsElement.TryGetProperty("windows", out JsonElement windowsElement) && windowsElement.GetBoolean())
                appInfo.Platforms.Add("Windows");

            if (platformsElement.TryGetProperty("mac", out JsonElement macElement) && macElement.GetBoolean())
                appInfo.Platforms.Add("Mac");

            if (platformsElement.TryGetProperty("linux", out JsonElement linuxElement) && linuxElement.GetBoolean())
                appInfo.Platforms.Add("Linux");
        }

        if (dataElement.TryGetProperty("header_image", out JsonElement headerImageElement))
        {
            appInfo.ImageUrl = headerImageElement.GetString() ?? string.Empty;
        }

        ParseTags(appInfo, dataElement);

        return appInfo;
    }

    private static void ParseTags(SteamAppInfo appInfo, JsonElement dataElement)
    {
        if (dataElement.TryGetProperty("genres", out JsonElement genresElement))
        {
            foreach (var genre in genresElement.EnumerateArray())
            {
                if (genre.TryGetProperty("description", out JsonElement descriptionElement))
                {
                    string genreName = descriptionElement.GetString();
                    if (!string.IsNullOrEmpty(genreName))
                    {
                        appInfo.Tags.Add(genreName);
                    }
                }
            }
        }

        if (dataElement.TryGetProperty("categories", out JsonElement categoriesElement))
        {
            foreach (var category in categoriesElement.EnumerateArray())
            {
                if (category.TryGetProperty("description", out JsonElement descriptionElement))
                {
                    string categoryName = descriptionElement.GetString();
                    if (!string.IsNullOrEmpty(categoryName))
                    {
                        appInfo.Tags.Add(categoryName);
                    }
                }
            }
        }
    }
}