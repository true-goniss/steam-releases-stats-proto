using HtmlAgilityPack;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace ParseSteamDb
{
    interface IGameReleaseInfoParser
    {
        List<GameReleaseInfo> ParseGames(string source, int defaultYear);
    }

    internal class SteamReleasesParser : IGameReleaseInfoParser
    {

        // parses : https://store.steampowered.com/search/results/?query&start={start}&count={count}&dynamic_data=&sort_by=Released_DESC&supportedlang=english&filter=popularnew&infinite=1
        public List<GameReleaseInfo> ParseGames(string jsonStr, int defaultYear)
        {
            List<GameReleaseInfo> releases = new List<GameReleaseInfo>();

            if (string.IsNullOrWhiteSpace(jsonStr))
            {
                //_logger.LogWarning("Empty response from Steam for new releases");
                return releases;
            }

            var doc = JsonDocument.Parse(jsonStr);
            string resultsHtml = "";

            if (doc.RootElement.TryGetProperty("results_html", out var r))
                resultsHtml = r.GetString() ?? "";
            else if (doc.RootElement.TryGetProperty("results", out var r2))
                resultsHtml = r2.GetString() ?? "";

            if (string.IsNullOrEmpty(resultsHtml))
            {
                //_logger.LogWarning("No results_html found in Steam response");
                return releases;
            }

            if (doc.RootElement.TryGetProperty("results_html", out var rr))
                resultsHtml = rr.GetString() ?? "";
            else if (doc.RootElement.TryGetProperty("results", out var rr2))
                resultsHtml = rr2.GetString() ?? "";

            if (string.IsNullOrEmpty(resultsHtml))
            {
                //_logger.LogWarning("No results_html found in Steam response");
                return releases;
            }

            releases = ParseReleasesFromHtml(resultsHtml, defaultYear);

            return releases;
        }

        private List<GameReleaseInfo> ParseReleasesFromHtml(string html, int year)
        {
            var releases = new List<GameReleaseInfo>();
            var htmlDoc = new HtmlDocument();
            htmlDoc.LoadHtml(html);

            var gameNodes = htmlDoc.DocumentNode.SelectNodes("//a[contains(@class, 'search_result_row')]");

            if (gameNodes == null)
            {
                //_logger.LogWarning("No game nodes found in HTML");
                return releases;
            }


            
            foreach (var node in gameNodes)
            {
                try
                {
                    var release = ParseGameRelease(node, year);
                    if (release != null)
                    {
                        releases.Add(release);
                    }
                }
                catch (Exception ex)
                {
                    //_logger.LogWarning(ex, "Error parsing game node");
                }
            }

            return releases;
        }

        private GameReleaseInfo ParseGameRelease(HtmlNode node, int year)
        {
            var appId = node.GetAttributeValue("data-ds-appid", "");
            if (string.IsNullOrEmpty(appId))
            {
                var href = node.GetAttributeValue("href", "");
                var match = Regex.Match(href, @"/app/(\d+)");
                if (match.Success)
                {
                    appId = match.Groups[1].Value;
                }
                else
                {
                    return null;
                }
            }

            var titleNode = node.SelectSingleNode(".//span[@class='title']");
            var title = titleNode?.InnerText.Trim();

            var releaseDateNode = node.SelectSingleNode(".//div[contains(@class, 'search_released')]");
            var releaseDateString = releaseDateNode?.InnerText.Trim();
            var releaseDate = ParseUtils.ParseReleaseDate(releaseDateString, year);

            var reviewNode = node.SelectSingleNode(".//span[contains(@class, 'search_review_summary')]");
            var reviewTooltip = reviewNode?.GetAttributeValue("data-tooltip-html", "");
            //ParseReviewData(reviewTooltip, out string reviewSummary, out int reviewCount, out int positiveReviews);

            var platformNodes = node.SelectNodes(".//span[contains(@class, 'platform_img')]");
            var platforms = platformNodes?
                .Select(p => p.GetAttributeValue("class", "").Replace("platform_img", "").Trim())
                .Where(p => !string.IsNullOrEmpty(p))
                .ToArray() ?? Array.Empty<string>();

            //ParsePriceData(node, out decimal? originalPrice, out decimal? finalPrice, out int discountPercent, out bool isFree);

            return new GameReleaseInfo
            {
                AppId = appId,
                Name = title,
                ReleaseDateStr = releaseDateString,
                ReleaseDate = releaseDate,
                Followers = -999
                //ReviewSummary = reviewSummary,
                //ReviewCount = reviewCount,
                //PositiveReviews = positiveReviews,
                //Platforms = platforms,
                //OriginalPrice = originalPrice,
                //FinalPrice = finalPrice,
                //DiscountPercent = discountPercent,
                //IsFree = isFree
            };
        }
    }
}
