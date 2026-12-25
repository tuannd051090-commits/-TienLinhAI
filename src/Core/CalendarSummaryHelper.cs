using System.Globalization;

namespace TienLinh;

public static class CalendarSummaryHelper
{
    public static bool IsPastSchedule(ScheduleItem item, DateTime now)
    {
        if (!DateTime.TryParseExact(item.DateYmd, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return false;
        }
        if (date.Date < now.Date) return true;
        if (date.Date > now.Date) return false;
        return string.CompareOrdinal(item.Time, now.ToString("HH:mm")) < 0;
    }

    public static string BuildTodayBubbleMessage(IEnumerable<ScheduleItem> schedules, DateTime now, bool updated)
    {
        if (updated) return "Đã ghi lại lịch trình mới!";

        string today = now.ToString("yyyy-MM-dd");
        var todayEvents = schedules
            .Where(s => s.DateYmd == today)
            .OrderBy(s => s.Time, StringComparer.Ordinal)
            .ToList();

        if (todayEvents.Count == 0)
        {
            return "Hôm nay chưa có lịch nào.";
        }

        string nowHm = now.ToString("HH:mm");
        var nextEv = todayEvents.FirstOrDefault(s => string.CompareOrdinal(s.Time, nowHm) >= 0);
        if (nextEv != null)
        {
            return $"Hôm nay có {todayEvents.Count} lịch. Sắp tới: {nextEv.Time} {nextEv.Title}";
        }

        var lastEv = todayEvents[^1];
        return $"Hôm nay có {todayEvents.Count} lịch, tất cả đã qua (gần nhất: {lastEv.Time} {lastEv.Title}).";
    }
}
