using System;
using System.Collections.Generic;
using System.Globalization;

static class ParseUtils
{
    private static readonly Dictionary<string, string> _russianMonths = new Dictionary<string, string>
    {
        {"янв.", "Jan"}, {"фев.", "Feb"}, {"мар.", "Mar"}, {"апр.", "Apr"},
        {"май", "May"}, {"июн.", "Jun"}, {"июл.", "Jul"}, {"авг.", "Aug"},
        {"сен.", "Sep"}, {"окт.", "Oct"}, {"ноя.", "Nov"}, {"дек.", "Dec"}
    };

    public static DateTime? ParseReleaseDate(string dateString, int year)
    {
        if (string.IsNullOrWhiteSpace(dateString))
            return null;

        try
        {
            // Сначала общие форматы
            if (DateTime.TryParse(dateString, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime result))
            {
                return result;
            }

            var normalizedDate = dateString
                .Replace("г.", "")
                .Replace(",", "")
                .Trim();

            foreach (var month in _russianMonths)
            {
                normalizedDate = normalizedDate.Replace(month.Key, month.Value);
            }

            // Форматы с годом
            var formatsWithYear = new[]
            {
                "d MMM yyyy",
                "d MMM. yyyy",
                "MMM d yyyy",
                "MMM. d yyyy",
                "yyyy MMM d",
                "yyyy MMM. d",
                "d MMM yy",
                "d MMM. yy",
                "MMM d, yyyy",  // формат "Aug 21, 2012"
                "MMM. d, yyyy"
            };

            foreach (var format in formatsWithYear)
            {
                if (DateTime.TryParseExact(normalizedDate, format,
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out result))
                {
                    return result;
                }
            }

            // Форматы без года (используют год переданный в функцию)
            var formatsWithoutYear = new[]
            {
                "d MMM",
                "d MMM.",
                "MMM d",
                "MMM. d"
            };

            foreach (var format in formatsWithoutYear)
            {
                if (DateTime.TryParseExact(normalizedDate, format,
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out result))
                {
                    return new DateTime(year, result.Month, result.Day);
                }
            }

            // если остальное не сработало
            if (DateTime.TryParse(normalizedDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out result))
            {
                if (result.Year <= 1 || result.Year == DateTime.Now.Year)
                {
                    return new DateTime(year, result.Month, result.Day);
                }
                return result;
            }
        }
        catch (Exception ex)
        {
            // _logger.LogDebug(ex, "Error parsing date: {DateString}", dateString);
        }

        return null;
    }
}