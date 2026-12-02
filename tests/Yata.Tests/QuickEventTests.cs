using Yata.Services;

namespace Yata.Tests;

/// <summary>Fork: events typed in one line in the Agenda.</summary>
public class QuickEventTests
{
    private static readonly DateTime Day = new(2026, 12, 4);

    [Theory]
    [InlineData("18:30 Gym", 18, 30, 19, 30, "Gym")]
    [InlineData("18h Gym", 18, 0, 19, 0, "Gym")]
    [InlineData("9.15 Dentist", 9, 15, 10, 15, "Dentist")]
    [InlineData("9-11 Class", 9, 0, 11, 0, "Class")]
    [InlineData("18:30-20 Dinner with Ana", 18, 30, 20, 0, "Dinner with Ana")]
    [InlineData("10:00 – 10:45 Call", 10, 0, 10, 45, "Call")]
    public void Timed(string text, int h1, int m1, int h2, int m2, string title)
    {
        var e = QuickEvent.Parse(text, Day)!;
        Assert.False(e.AllDay);
        Assert.Equal(Day.AddHours(h1).AddMinutes(m1), e.Start);
        Assert.Equal(Day.AddHours(h2).AddMinutes(m2), e.End);
        Assert.Equal(title, e.Title);
    }

    [Fact]
    public void Range_past_midnight_ends_the_next_day()
    {
        var e = QuickEvent.Parse("22-1 Party", Day)!;
        Assert.Equal(Day.AddDays(1).AddHours(1), e.End);
    }

    [Theory]
    [InlineData("Mum's birthday")]
    [InlineData("2 beers with Leo")] // a bare number isn't a time
    [InlineData("25:00 Nope")]       // nor an impossible hour
    public void All_day(string text)
    {
        var e = QuickEvent.Parse(text, Day)!;
        Assert.True(e.AllDay);
        Assert.Equal(text, e.Title);
        Assert.Equal(Day, e.Start);
        Assert.Equal(Day.AddDays(1), e.End);
    }

    [Fact]
    public void Blank_is_nothing() => Assert.Null(QuickEvent.Parse("   ", Day));

    [Fact]
    public void All_day_json_uses_dates()
    {
        var json = QuickEvent.Parse("Holiday", Day)!.ToJson();
        Assert.Contains("\"start\":{\"date\":\"2026-12-04\"}", json);
        Assert.Contains("\"end\":{\"date\":\"2026-12-05\"}", json);
    }

    [Fact]
    public void Timed_json_uses_date_time_with_offset()
    {
        // Parsed, not matched as text: the serializer escapes the offset's "+" as \u002B.
        using var doc = System.Text.Json.JsonDocument.Parse(QuickEvent.Parse("18:30 Gym", Day)!.ToJson());
        Assert.Equal("Gym", doc.RootElement.GetProperty("summary").GetString());
        Assert.Matches(@"^2026-12-04T18:30:00[+-]\d\d:\d\d$", doc.RootElement.GetProperty("start").GetProperty("dateTime").GetString());
    }
}
