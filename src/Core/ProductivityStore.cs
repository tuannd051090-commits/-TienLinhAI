using System.Text.Json;

namespace TienLinh;

public sealed class AlarmItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Time { get; set; } = "07:00"; // HH:mm
    public string DaysLabel { get; set; } = "Thứ 2 – Thứ 6";
    public int DaysMask { get; set; } = 0b0111110; // Mon..Fri (bit 0=Sun..6=Sat), 0 = one-time
    public string Label { get; set; } = "Chuẩn bị đi học";
    public bool Enabled { get; set; } = true;
    public string? LastFiredYmd { get; set; }
    public string? LastNotifiedMissedYmd { get; set; }
}

public sealed class ScheduleItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string DateYmd { get; set; } = ""; // yyyy-MM-dd
    public string Time { get; set; } = "08:00";
    public string? ReminderTime { get; set; } // optional HH:mm
    public string? LastRemindedYmd { get; set; }
    public string Icon { get; set; } = "📌";
    public string Title { get; set; } = "";
}

public sealed class DailyTaskItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string DateYmd { get; set; } = ""; // yyyy-MM-dd
    public string Title { get; set; } = "";
    public bool Done { get; set; }
    public bool Priority { get; set; }
    public bool RewardGranted { get; set; }
}

public sealed class NoteImageItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string FileName { get; set; } = "";
    public string Caption { get; set; } = "";
    public string AddedIso { get; set; } = DateTime.Now.ToString("o");
}

public sealed class NoteItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = "Ghi chú mới";
    public string Content { get; set; } = "";
    public bool Pinned { get; set; }
    public string CreatedIso { get; set; } = DateTime.Now.ToString("o");
    public string UpdatedIso { get; set; } = DateTime.Now.ToString("o");
    public List<NoteImageItem> Images { get; set; } = [];
}

public sealed class DailyActivityRecord
{
    public string DateYmd { get; set; } = ""; // yyyy-MM-dd
    public int FocusMinutes { get; set; }
    public int TasksCompleted { get; set; }
    public int SpiritEarned { get; set; }
}

public sealed class ProductivityData
{
    public string NoteText { get; set; } = "";
    public string? SelectedNoteId { get; set; }
    public bool AutoTimestampNotes { get; set; } = true;
    public bool ShowLunarCalendar { get; set; } = true;
    public bool CalendarMonthExpanded { get; set; } = false;
    public int SpiritPoints { get; set; }
    public int FocusSessions { get; set; }
    public List<AlarmItem> Alarms { get; set; } = [];
    public List<ScheduleItem> Schedules { get; set; } = [];
    public List<DailyTaskItem> DailyTasks { get; set; } = [];
    public List<NoteItem> Notes { get; set; } = [];
    public List<DailyActivityRecord> DailyStats { get; set; } = [];
    public HashSet<string> CompletedSessionIds { get; set; } = [];
    public List<ComboSequence> Combos { get; set; } = [];

    public static ProductivityData CreateDefault(DateTime today)
    {
        return new ProductivityData
        {
            Notes =
            [
                new NoteItem { Title = "Ghi chú hôm nay", Content = "", Pinned = true }
            ]
        };
    }

    public void EnsureNotesMigrated()
    {
        if (Notes.Count == 0)
        {
            Notes.Add(new NoteItem
            {
                Title = "Ghi chú hôm nay",
                Content = NoteText ?? "",
                Pinned = true
            });
        }

        string fallbackIso = DateTime.Now.ToString("o");
        foreach (var note in Notes)
        {
            note.Images ??= [];
            if (string.IsNullOrWhiteSpace(note.UpdatedIso))
                note.UpdatedIso = string.IsNullOrWhiteSpace(note.CreatedIso) ? fallbackIso : note.CreatedIso;
            if (string.IsNullOrWhiteSpace(note.CreatedIso))
                note.CreatedIso = note.UpdatedIso;
        }

        if (string.IsNullOrEmpty(SelectedNoteId) || Notes.All(n => n.Id != SelectedNoteId))
            SelectedNoteId = Notes.OrderByDescending(n => n.Pinned).First().Id;
    }

    public DailyActivityRecord GetOrCreateDay(DateTime date)
    {
        string ymd = date.ToString("yyyy-MM-dd");
        var rec = DailyStats.FirstOrDefault(x => x.DateYmd == ymd);
        if (rec == null)
        {
            rec = new DailyActivityRecord { DateYmd = ymd };
            DailyStats.Add(rec);
        }
        return rec;
    }

    public bool TryCompleteFocusSession(string sessionId, int minutes, int spiritReward, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(sessionId) || !CompletedSessionIds.Add(sessionId))
            return false;
        SpiritPoints += spiritReward;
        FocusSessions++;
        var day = GetOrCreateDay(now);
        day.FocusMinutes += Math.Max(0, minutes);
        day.SpiritEarned += Math.Max(0, spiritReward);
        return true;
    }

    public bool TryGrantTaskReward(DailyTaskItem task, int spiritReward, DateTime now)
    {
        if (!task.Done || task.RewardGranted) return false;
        task.RewardGranted = true;
        SpiritPoints += spiritReward;
        var day = GetOrCreateDay(now);
        day.TasksCompleted++;
        day.SpiritEarned += Math.Max(0, spiritReward);
        return true;
    }

    public IReadOnlyList<DailyActivityRecord> GetWeekStats(DateTime referenceDate)
    {
        int diff = ((int)referenceDate.DayOfWeek + 6) % 7;
        var monday = referenceDate.Date.AddDays(-diff);
        var list = new List<DailyActivityRecord>(7);
        for (int i = 0; i < 7; i++)
        {
            string ymd = monday.AddDays(i).ToString("yyyy-MM-dd");
            list.Add(DailyStats.FirstOrDefault(x => x.DateYmd == ymd) ?? new DailyActivityRecord { DateYmd = ymd });
        }
        return list;
    }
}

public sealed partial class Store
{
    public ProductivityData LoadProductivity(DateTime? today = null)
    {
        var raw = Run("SELECT data FROM productivity WHERE id=1");
        var data = raw == null
            ? ProductivityData.CreateDefault(today ?? DateTime.Today)
            : JsonSerializer.Deserialize<ProductivityData>(raw) ?? ProductivityData.CreateDefault(today ?? DateTime.Today);
        data.EnsureNotesMigrated();
        return data;
    }

    public void SaveProductivity(ProductivityData data)
    {
        Run("BEGIN IMMEDIATE");
        try
        {
            Run("INSERT OR REPLACE INTO productivity VALUES(1,?)", JsonSerializer.Serialize(data));
            Run("COMMIT");
        }
        catch { Run("ROLLBACK"); throw; }
    }
}
