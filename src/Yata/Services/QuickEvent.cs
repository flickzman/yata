using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Yata.Services;

/// <summary>
/// Fork: an event typed in the Agenda in one line. "18:30 Gym", "18h Gym", "9-11 Class", "18:30-20 Dinner";
/// without a time it's an all-day event. Timed events last an hour unless an end is given.
/// </summary>
public sealed record QuickEvent(string Title, DateTime Start, DateTime End, bool AllDay)
{
    private static readonly Regex Timed = new(
        @"^(?<h1>\d{1,2})(?:(?<sep>[:.h])(?<m1>\d{2})?)?(?:\s*[-–]\s*(?<h2>\d{1,2})(?:[:.h](?<m2>\d{2})?)?)?\s+(?<title>\S.*)$",
        RegexOptions.CultureInvariant);

    public static QuickEvent? Parse(string text, DateTime day)
    {
        text = text.Trim();
        if (text.Length == 0)
            return null;
        day = day.Date;

        var m = Timed.Match(text);
        // "2 beers" isn't a time: a bare number only counts when it's a range ("9-11 Class").
        if (m.Success && (m.Groups["sep"].Success || m.Groups["h2"].Success) &&
            TryTime(m.Groups["h1"].Value, m.Groups["m1"].Value, out var start))
        {
            var from = day + start;
            var to = from.AddHours(1);
            if (m.Groups["h2"].Success)
            {
                if (!TryTime(m.Groups["h2"].Value, m.Groups["m2"].Value, out var end))
                    return new QuickEvent(text, day, day.AddDays(1), true);
                to = day + end;
                if (to <= from)
                    to = to.AddDays(1); // "22-1 Party" ends after midnight.
            }
            return new QuickEvent(m.Groups["title"].Value.Trim(), from, to, false);
        }
        return new QuickEvent(text, day, day.AddDays(1), true);
    }

    private static bool TryTime(string hours, string minutes, out TimeSpan time)
    {
        time = default;
        int h = int.Parse(hours, CultureInfo.InvariantCulture);
        int min = minutes.Length > 0 ? int.Parse(minutes, CultureInfo.InvariantCulture) : 0;
        if (h > 23 || min > 59)
            return false;
        time = new TimeSpan(h, min, 0);
        return true;
    }

    /// <summary>The body for Google Calendar's events.insert.</summary>
    public string ToJson()
    {
        static Dictionary<string, string> When(DateTime t, bool allDay) => allDay
            ? new() { ["date"] = t.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) }
            : new() { ["dateTime"] = new DateTimeOffset(t).ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture) };

        return JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["summary"] = Title,
            ["start"] = When(Start, AllDay),
            ["end"] = When(End, AllDay),
        });
    }
}
