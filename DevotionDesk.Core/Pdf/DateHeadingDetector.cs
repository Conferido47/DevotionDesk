using System.Globalization;
using System.Text.RegularExpressions;

namespace DevotionDesk.Core.Pdf;

public static class DateHeadingDetector
{
    public static IReadOnlyList<string> BuildSearchQueries(DateTime date)
    {
        var monthFull = date.ToString("MMMM", CultureInfo.InvariantCulture);
        var monthAbbr = date.ToString("MMM", CultureInfo.InvariantCulture);
        var day = date.Day;
        var dayOrdinal = ToOrdinal(day);

        return new[]
        {
            $"{monthFull} {day}",
            $"{monthFull} {dayOrdinal}",
            $"{monthAbbr}. {day}",
            $"{monthAbbr} {day}",
            $"{monthAbbr}. {dayOrdinal}",
            $"{day} {monthFull}",
            $"{dayOrdinal} {monthFull}",
            $"{day} {monthAbbr}",
            $"{monthFull.ToUpperInvariant()} {day}"
        }.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    public static bool PageContainsDateHeading(string? pageText, DateTime date)
        => FindMatchIndex(pageText, date) >= 0;

    public static int? FindFirstPage(IReadOnlyList<string> pageTexts, DateTime date)
    {
        if (pageTexts == null)
            return null;

        for (var i = 0; i < pageTexts.Count; i++)
        {
            if (PageContainsDateHeading(pageTexts[i], date))
                return i + 1;
        }

        return null;
    }

    public static int FindMatchIndex(string? pageText, DateTime date)
    {
        if (string.IsNullOrWhiteSpace(pageText))
            return -1;

        var text = Regex.Replace(pageText, @"\s+", " ");
        foreach (var query in BuildSearchQueries(date))
        {
            var idx = IndexOfHeading(text, query);
            if (idx >= 0)
                return idx;
        }

        return -1;
    }

    private static int IndexOfHeading(string text, string query)
    {
        var start = 0;
        while (start < text.Length)
        {
            var idx = text.IndexOf(query, start, StringComparison.OrdinalIgnoreCase);
            if (idx < 0)
                return -1;

            var beforeOk = idx == 0 || !char.IsLetterOrDigit(text[idx - 1]);
            var after = idx + query.Length;
            var afterOk = after >= text.Length || !char.IsLetterOrDigit(text[after]);
            if (beforeOk && afterOk)
                return idx;

            start = idx + 1;
        }

        return -1;
    }

    private static string ToOrdinal(int day)
    {
        var rem100 = day % 100;
        if (rem100 is 11 or 12 or 13)
            return day + "th";

        return (day % 10) switch
        {
            1 => day + "st",
            2 => day + "nd",
            3 => day + "rd",
            _ => day + "th"
        };
    }
}
