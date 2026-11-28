using Rascio.App.Core.Formatting;

namespace Rascio.App.Core.Tests;

public class ScoreTextTests
{
    [Theory]
    [InlineData(100, "Sehr gut")]
    [InlineData(75, "Sehr gut")]
    [InlineData(74, "Gut")]
    [InlineData(50, "Gut")]
    [InlineData(49, "Mäßig")]
    [InlineData(25, "Mäßig")]
    [InlineData(24, "Schlecht")]
    [InlineData(0, "Schlecht")]
    public void Rating_label_follows_score_bands(int score, string expected)
    {
        Assert.Equal(expected, ScoreText.Label(ScoreText.Rate(score)));
    }

    [Fact]
    public void Times_are_shown_in_local_time()
    {
        var utc = new DateTimeOffset(2026, 12, 9, 22, 30, 0, TimeSpan.Zero);

        Assert.Equal("23:30", ScoreText.Time(utc, Samples.Berlin));
    }

    [Fact]
    public void Summer_time_is_respected()
    {
        var utc = new DateTimeOffset(2026, 7, 1, 22, 0, 0, TimeSpan.Zero);

        Assert.Equal("00:00", ScoreText.Time(utc, Samples.Berlin));
    }

    [Fact]
    public void Window_text_spans_midnight()
    {
        var start = new DateTimeOffset(2026, 12, 9, 23, 0, 0, TimeSpan.Zero);

        Assert.Equal("00:00–02:00 Uhr", ScoreText.Window(start, start.AddHours(2), Samples.Berlin));
    }

    [Fact]
    public void Day_text_names_the_evening_the_night_starts()
    {
        var friday = new DateTimeOffset(2026, 11, 27, 15, 0, 0, TimeSpan.Zero);

        // Feste Kuerzel statt Kultur-Daten: ICU liefert je nach System "Fr" oder "Fr.".
        Assert.Equal("Fr. 27.11.", ScoreText.Day(friday, Samples.Berlin));
    }
}
