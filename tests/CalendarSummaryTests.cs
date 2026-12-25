using Xunit;

namespace TienLinh.Tests;

public sealed class CalendarSummaryTests
{
    [Fact]
    public void BuildTodayBubbleMessage_AllPastSchedules_DoesNotSayUpcoming()
    {
        var now = new DateTime(2026, 12, 25, 15, 59, 0);
        var schedules = new[]
        {
            new ScheduleItem { DateYmd = "2026-12-25", Time = "08:00", Title = "test" }
        };

        string msg = CalendarSummaryHelper.BuildTodayBubbleMessage(schedules, now, updated: false);
        Assert.DoesNotContain("Sắp tới", msg);
        Assert.Contains("đã qua", msg);
        Assert.Contains("08:00 test", msg);
    }

    [Fact]
    public void BuildTodayBubbleMessage_WithUpcomingSchedule_PicksFirstNotPassed()
    {
        var now = new DateTime(2026, 12, 25, 12, 0, 0);
        var schedules = new[]
        {
            new ScheduleItem { DateYmd = "2026-12-25", Time = "08:00", Title = "Ăn sáng" },
            new ScheduleItem { DateYmd = "2026-12-25", Time = "14:30", Title = "Họp nhóm" },
            new ScheduleItem { DateYmd = "2026-12-25", Time = "18:00", Title = "Tập thể dục" }
        };

        string msg = CalendarSummaryHelper.BuildTodayBubbleMessage(schedules, now, updated: false);
        Assert.Equal("Hôm nay có 3 lịch. Sắp tới: 14:30 Họp nhóm", msg);
    }

    [Fact]
    public void BuildTodayBubbleMessage_EmptyToday_ReturnsNoScheduleMessage()
    {
        var now = new DateTime(2026, 12, 25, 10, 0, 0);
        var schedules = new[]
        {
            new ScheduleItem { DateYmd = "2026-12-26", Time = "09:00", Title = "Ngày mai" }
        };

        string msg = CalendarSummaryHelper.BuildTodayBubbleMessage(schedules, now, updated: false);
        Assert.Equal("Hôm nay chưa có lịch nào.", msg);
    }

    [Theory]
    [InlineData("2026-12-24", "23:59", true)]
    [InlineData("2026-12-25", "08:00", true)]
    [InlineData("2026-12-25", "15:59", false)]
    [InlineData("2026-12-25", "18:00", false)]
    [InlineData("2026-12-26", "07:00", false)]
    public void IsPastSchedule_EvaluatesDateAndTimeAccurately(string ymd, string time, bool expectedPast)
    {
        var now = new DateTime(2026, 12, 25, 15, 59, 0);
        var item = new ScheduleItem { DateYmd = ymd, Time = time, Title = "test" };
        Assert.Equal(expectedPast, CalendarSummaryHelper.IsPastSchedule(item, now));
    }
}
