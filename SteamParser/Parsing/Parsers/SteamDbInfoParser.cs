using System.Text.RegularExpressions;
using System.Collections.Generic;
using System;

interface IGameReleaseInfoParser
{
    List<GameReleaseInfo> ParseGames(string htmlContent, int defaultYear);
}

public class SteamDbInfoParser : IGameReleaseInfoParser
{
    //parses: html result from "https://steamdb.info/upcoming/?sort=followers_desc&week=" + week
    public List<GameReleaseInfo> ParseGames(string htmlContent, int defaultYear)
    {
        var games = new List<GameReleaseInfo>();

        // поиск строк таблицы с играми
        string tableRowPattern = @"<tr\s+class=""app""[^>]*data-appid=""(\d+)""[^>]*>(?:.|\s)*?</tr>";
        MatchCollection rowMatches = Regex.Matches(htmlContent, tableRowPattern, RegexOptions.Singleline | RegexOptions.IgnoreCase);

        string gameNamePattern = @"<a\s+class=""b""\s+href=""[^""]*/app/(\d+)/[^""]*""[^>]*>([^<]+)</a>";
        string releaseDatePattern = @"<td\s+data-sort=""\d+""[^>]*>([^<]+)</td>\s*<td\s+data-sort=""(\d+)""[^>]*>([\d,]+)</td>";

        foreach (Match rowMatch in rowMatches)
        {
            string rowHtml = rowMatch.Value;

            // название игры и AppID
            Match gameMatch = Regex.Match(rowHtml, gameNamePattern, RegexOptions.Singleline | RegexOptions.IgnoreCase);
            if (!gameMatch.Success) continue;

            string appId = gameMatch.Groups[1].Value;
            string gameName = gameMatch.Groups[2].Value.Trim();

            // дата релиза и подписчики
            Match dataMatch = Regex.Match(rowHtml, releaseDatePattern, RegexOptions.Singleline | RegexOptions.IgnoreCase);

            string releaseDateString = "";
            int followers = 0;
            DateTime? releaseDate = DateTime.Now.AddYears(99);

            if (dataMatch.Success && dataMatch.Groups.Count >= 4)
            {
                releaseDateString = dataMatch.Groups[1].Value.Trim();
                string followersText = dataMatch.Groups[3].Value.Trim();
                releaseDate = ParseUtils.ParseReleaseDate(releaseDateString, defaultYear);

                // followers в int
                if (int.TryParse(followersText.Replace(",", ""), out int parsedFollowers))
                {
                    followers = parsedFollowers;
                }
            }

            games.Add(new GameReleaseInfo
            {
                AppId = appId,
                Name = gameName,
                ReleaseDateStr = releaseDateString,
                ReleaseDate = releaseDate,
                Followers = followers
            });
        }

        return games;
    }
}