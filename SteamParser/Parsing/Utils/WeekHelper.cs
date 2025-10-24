using System;
using System.Collections.Generic;
using System.Globalization;

public static class WeekHelper
{
    /*
        Принимает начальную и конечную дату
        Возвращает список недель в формате типа [ "2025W40" ]
    */
    public static List<string> GetWeeksInRange(DateTime startDate, DateTime endDate)
    {
        if (startDate > endDate)
            throw new ArgumentException("GetWeeksInRange: Start date cannot be after end date");

        var weeks = new List<string>();
        var currentWeekStart = GetStartOfWeek(startDate);

        while (currentWeekStart <= endDate)
        {
            var year = currentWeekStart.Year;
            var week = GetIso8601WeekOfYear(currentWeekStart);

            weeks.Add($"{year}W{week:D2}");

            // Переход к следующей неделе
            currentWeekStart = currentWeekStart.AddDays(7);
        }

        return weeks;
    }

    // начало недели (понедельник) для указанной даты
    private static DateTime GetStartOfWeek(DateTime date)
    {
        var diff = date.DayOfWeek - DayOfWeek.Monday;
        if (diff < 0)
            diff += 7;

        return date.AddDays(-1 * diff).Date;
    }

    // номер недели по стандарту ISO 8601
    private static int GetIso8601WeekOfYear(DateTime date)
    {
        var day = CultureInfo.InvariantCulture.Calendar.GetDayOfWeek(date);
        if (day >= DayOfWeek.Monday && day <= DayOfWeek.Wednesday)
        {
            date = date.AddDays(3);
        }

        return CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(
            date,
            CalendarWeekRule.FirstFourDayWeek,
            DayOfWeek.Monday);
    }
}