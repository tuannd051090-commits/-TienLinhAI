using System.IO;
using TienLinh;
using Xunit;

namespace TienLinh.Tests;

public class ProductivityTests
{
    [Fact]
    public void CreateDefault_StartsWithZeroStats_NoHardcoded90()
    {
        var today = new DateTime(2026, 12, 23);
        var data = ProductivityData.CreateDefault(today);

        Assert.Equal(0, data.SpiritPoints);
        Assert.Equal(0, data.FocusSessions);
        Assert.Empty(data.DailyStats);
        Assert.Single(data.Notes);
    }

    [Fact]
    public void TryCompleteFocusSession_DeduplicatesById()
    {
        var today = new DateTime(2026, 12, 23);
        var data = ProductivityData.CreateDefault(today);

        Assert.True(data.TryCompleteFocusSession("sess-1", 25, 25, today));
        Assert.False(data.TryCompleteFocusSession("sess-1", 25, 25, today));

        Assert.Equal(25, data.SpiritPoints);
        Assert.Equal(1, data.FocusSessions);
        Assert.Equal(25, data.GetOrCreateDay(today).FocusMinutes);
        Assert.Equal(25, data.GetOrCreateDay(today).SpiritEarned);
    }

    [Fact]
    public void TryGrantTaskReward_DoesNotRepeatOnUntickAndRetick()
    {
        var today = new DateTime(2026, 12, 23);
        var data = ProductivityData.CreateDefault(today);
        var task = new DailyTaskItem { DateYmd = "2026-12-23", Title = "Ôn bài", Done = true };

        Assert.True(data.TryGrantTaskReward(task, 5, today));
        task.Done = false;
        Assert.False(data.TryGrantTaskReward(task, 5, today));
        task.Done = true;
        Assert.False(data.TryGrantTaskReward(task, 5, today));

        Assert.Equal(5, data.SpiritPoints);
        Assert.Equal(1, data.GetOrCreateDay(today).TasksCompleted);
    }

    [Fact]
    public void GetWeekStats_ReturnsSevenDaysMondayToSunday()
    {
        var wed = new DateTime(2026, 12, 23); // Wednesday
        var data = ProductivityData.CreateDefault(wed);
        data.TryCompleteFocusSession("s1", 30, 30, wed);

        var week = data.GetWeekStats(wed);
        Assert.Equal(7, week.Count);
        Assert.Equal("2026-12-21", week[0].DateYmd); // Monday
        Assert.Equal(30, week[2].FocusMinutes);     // Wednesday
        Assert.Equal("2026-12-27", week[6].DateYmd); // Sunday
    }

    [Fact]
    public void Store_SaveAndLoadProductivity_RoundTripsAllSixPanelsData()
    {
        string dir = Path.Combine(Path.GetTempPath(), "tienlinh-prod-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            using var store = new Store(Path.Combine(dir, "pet.db"));
            var today = new DateTime(2026, 12, 23);
            var data = store.LoadProductivity(today);

            data.Schedules.Add(new ScheduleItem { DateYmd = "2026-12-23", Time = "08:00", ReminderTime = "07:50", Title = "Học tiếng Anh" });
            data.DailyTasks.Add(new DailyTaskItem { DateYmd = "2026-12-23", Title = "Gửi báo cáo", Priority = true, Done = true });
            data.Alarms.Add(new AlarmItem { Time = "07:00", DaysMask = 0b1111111, DaysLabel = "Hằng ngày", Label = "Thức dậy", Enabled = true });
            data.Notes[0].Title = "Ý tưởng hôm nay";
            data.Notes[0].Content = "Ôn lại bài cũ";
            data.TryCompleteFocusSession("s-rt", 25, 25, today);

            store.SaveProductivity(data);
            var loaded = store.LoadProductivity(today);

            Assert.Single(loaded.Schedules);
            Assert.Equal("07:50", loaded.Schedules[0].ReminderTime);
            Assert.Single(loaded.DailyTasks);
            Assert.True(loaded.DailyTasks[0].Priority);
            Assert.Single(loaded.Alarms);
            Assert.Equal("Ý tưởng hôm nay", loaded.Notes[0].Title);
            Assert.Equal(25, loaded.SpiritPoints);
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void NativePanels_RenderAllSixWindows_WithoutExceptions()
    {
        Exception? threadEx = null;
        string outDir = @"C:\Users\ADMIN\.gemini\antigravity\brain\0079d2ce-20e6-4263-a52e-17b812bec9ad\scratch\native-shots";
        Directory.CreateDirectory(outDir);

        var t = new Thread(() =>
        {
            try
            {
                var today = DateTime.Today;
                var data = ProductivityData.CreateDefault(today);
                string ymd = today.ToString("yyyy-MM-dd");
                data.Schedules.Add(new ScheduleItem { DateYmd = ymd, Time = "08:00", Icon = "🎓", Title = "Học tiếng Anh" });
                data.Schedules.Add(new ScheduleItem { DateYmd = ymd, Time = "10:30", Icon = "📄", Title = "Nộp bài tập" });
                data.Schedules.Add(new ScheduleItem { DateYmd = ymd, Time = "14:00", Icon = "👥", Title = "Họp nhóm" });

                data.DailyTasks.Add(new DailyTaskItem { DateYmd = ymd, Title = "Ôn bài", Done = true });
                data.DailyTasks.Add(new DailyTaskItem { DateYmd = ymd, Title = "Gửi báo cáo", Done = true, Priority = true });
                data.DailyTasks.Add(new DailyTaskItem { DateYmd = ymd, Title = "Đọc tài liệu", Done = false });

                data.Alarms.Add(new AlarmItem { Time = "07:00", DaysMask = 127, DaysLabel = "Hằng ngày", Label = "Thức dậy", Enabled = true });
                data.Alarms.Add(new AlarmItem { Time = "12:00", DaysMask = 62, DaysLabel = "T2 – T6", Label = "Nghỉ trưa", Enabled = true });
                data.Alarms.Add(new AlarmItem { Time = "22:30", DaysMask = 127, DaysLabel = "Hằng ngày", Label = "Đi ngủ", Enabled = false });

                data.Notes[0].Title = "Ý tưởng hôm nay";
                data.Notes[0].Content = "Ôn lại bài cũ\nChuẩn bị tài liệu";
                data.TryCompleteFocusSession("demo-1", 45, 45, today);
                data.TryCompleteFocusSession("demo-2", 25, 25, today.AddDays(-1));
                data.TryCompleteFocusSession("demo-3", 60, 60, today.AddDays(-2));

                Action save = () => { };
                var prog = new Progress();

                void Capture(System.Windows.Window win, string name)
                {
                    win.Show();
                    win.UpdateLayout();
                    var frame = new System.Windows.Threading.DispatcherFrame();
                    win.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
                    System.Windows.Threading.Dispatcher.PushFrame(frame);

                    int w = Math.Max(1, (int)Math.Ceiling(win.ActualWidth));
                    int h = Math.Max(1, (int)Math.Ceiling(win.ActualHeight));
                    Assert.True(w >= 320, $"{name} width {w}");
                    Assert.True(h >= 250, $"{name} height {h}");

                    var rtb = new System.Windows.Media.Imaging.RenderTargetBitmap(w, h, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
                    rtb.Render(win);
                    var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
                    enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(rtb));
                    using var fs = File.Create(Path.Combine(outDir, $"{name}.png"));
                    enc.Save(fs);
                    win.Hide();
                }

                Capture(new CalendarWindow(data, save), "01-linh-lich");
                Capture(new TasksWindow(data, save), "02-viec-hom-nay");
                Capture(new FocusWindow(), "03-da-toa-tap-trung");
                Capture(new AlarmWindow(data, save), "04-linh-chung");
                Capture(new NotesWindow(data, save), "05-ghi-chu");
                Capture(new JournalWindow(data, prog), "06-nhat-ky-tu-luyen");
            }
            catch (Exception ex)
            {
                threadEx = ex;
            }
        });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        t.Join();
        Assert.Null(threadEx);
    }
}
