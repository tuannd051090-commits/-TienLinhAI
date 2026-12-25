using Xunit;

namespace TienLinh.Tests;

public sealed class LunarCalendarTests
{
    [Theory]
    [InlineData(2025, 1, 29, 1, 1, 2025, false)] // Tết Ất Tỵ
    [InlineData(2026, 2, 17, 1, 1, 2026, false)] // Tết Bính Ngọ
    [InlineData(2026, 12, 25, 17, 11, 2026, false)]
    public void SolarToLunar_MatchesKnownVietnameseDates(
        int sy, int sm, int sd,
        int expectedDay, int expectedMonth, int expectedYear, bool expectedLeap)
    {
        var lunar = VietnameseLunarCalendar.FromSolar(new DateTime(sy, sm, sd));
        Assert.Equal(expectedDay, lunar.Day);
        Assert.Equal(expectedMonth, lunar.Month);
        Assert.Equal(expectedYear, lunar.Year);
        Assert.Equal(expectedLeap, lunar.IsLeapMonth);
    }

    [Fact]
    public void YearCanChi_ReturnsExpectedSexagenaryName()
    {
        Assert.Equal("Ất Tỵ", VietnameseLunarCalendar.GetYearCanChi(2025));
        Assert.Equal("Bính Ngọ", VietnameseLunarCalendar.GetYearCanChi(2026));
    }

    [Fact]
    public void ProductivityData_DefaultsIncludeLunarToggleAndCollapsedWeek()
    {
        var data = ProductivityData.CreateDefault(new DateTime(2026, 12, 25));
        Assert.True(data.ShowLunarCalendar);
        Assert.False(data.CalendarMonthExpanded);
    }
}
