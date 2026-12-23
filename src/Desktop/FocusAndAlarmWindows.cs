#if NET10_0_OR_GREATER
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace TienLinh;

internal sealed class FocusWindow : Window
{
    readonly DispatcherTimer tick = new() { Interval = TimeSpan.FromMilliseconds(500) };
    readonly System.Windows.Shapes.Path arcPath = new()
    {
        Stroke = new LinearGradientBrush(Color.FromRgb(196, 154, 241), Color.FromRgb(249, 219, 152), 45),
        StrokeThickness = 5.5,
        StrokeStartLineCap = PenLineCap.Round,
        StrokeEndLineCap = PenLineCap.Round
    };
    readonly TextBlock timeText = new() { FontSize = 44, FontWeight = FontWeights.SemiBold, Foreground = ImmortalUi.TextPrimary, HorizontalAlignment = HorizontalAlignment.Center };
    readonly TextBlock stateText = new() { FontSize = 12, Foreground = ImmortalUi.MutedText, HorizontalAlignment = HorizontalAlignment.Center };
    readonly Button tabFocus;
    readonly Button tabBreak;
    readonly ComboBox focusDurBox;
    readonly ComboBox breakDurBox;
    readonly Button mainBtn;
    readonly Button stopBtn;

    bool isBreakTab;
    bool running;
    bool paused;
    int focusMinutes = 25;
    int breakMinutes = 5;
    TimeSpan remaining = TimeSpan.FromMinutes(25);
    DateTime? endUtc;
    string currentSessionId = Guid.NewGuid().ToString("N");

    public event Action<bool>? RunningChanged;
    public event Action<string, int, int>? SessionCompleted;

    public FocusWindow()
    {
        Width = 400;
        Height = 545;
        MinWidth = 320;
        ImmortalUi.CreateCard(this, "Đả tọa tập trung", out var body, panelKey: "focus");

        var dock = new DockPanel { Height = 422 };

        var tabs = new UniformGrid { Columns = 2, Margin = new Thickness(0, 2, 0, 14) };
        tabFocus = ImmortalUi.PillButton("Tập trung", true, (_, _) => SwitchTab(false), 19);
        tabBreak = ImmortalUi.PillButton("Nghỉ ngơi", false, (_, _) => SwitchTab(true), 19);
        tabFocus.Margin = new Thickness(0, 0, 4, 0);
        tabBreak.Margin = new Thickness(4, 0, 0, 0);
        tabs.Children.Add(tabFocus);
        tabs.Children.Add(tabBreak);
        DockPanel.SetDock(tabs, Dock.Top);
        dock.Children.Add(tabs);

        var footer = new StackPanel { Margin = new Thickness(0, 6, 0, 2) };
        var durRow = new Grid { Margin = new Thickness(0, 0, 0, 14) };
        durRow.ColumnDefinitions.Add(new ColumnDefinition());
        durRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
        durRow.ColumnDefinitions.Add(new ColumnDefinition());

        int[] focusOpts = [1, 15, 25, 45, 60];
        int[] breakOpts = [5, 10, 15];
        focusDurBox = new ComboBox { ItemsSource = focusOpts.Select(m => $"{m} phút").ToArray(), SelectedIndex = 2, ToolTip = "Thời lượng tập trung" };
        breakDurBox = new ComboBox { ItemsSource = breakOpts.Select(m => $"{m} phút nghỉ").ToArray(), SelectedIndex = 0, ToolTip = "Thời lượng nghỉ ngơi" };
        focusDurBox.SelectionChanged += (_, _) =>
        {
            if (focusDurBox.SelectedIndex < 0) return;
            focusMinutes = focusOpts[focusDurBox.SelectedIndex];
            if (!running && !paused && !isBreakTab) { remaining = TimeSpan.FromMinutes(focusMinutes); Draw(); }
        };
        breakDurBox.SelectionChanged += (_, _) =>
        {
            if (breakDurBox.SelectedIndex < 0) return;
            breakMinutes = breakOpts[breakDurBox.SelectedIndex];
            if (!running && !paused && isBreakTab) { remaining = TimeSpan.FromMinutes(breakMinutes); Draw(); }
        };
        Grid.SetColumn(breakDurBox, 2);
        durRow.Children.Add(focusDurBox);
        durRow.Children.Add(breakDurBox);
        footer.Children.Add(durRow);

        var btnRow = new Grid();
        btnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        btnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
        btnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        mainBtn = ImmortalUi.PillButton("▶  Bắt đầu", true, (_, _) => ToggleStartPause(), 22);
        mainBtn.Height = 44;
        mainBtn.FontSize = 14.5;
        stopBtn = ImmortalUi.PillButton("⏹ Dừng", false, (_, _) => StopSession(), 22);
        stopBtn.Height = 44;
        stopBtn.IsEnabled = false;
        Grid.SetColumn(stopBtn, 2);
        btnRow.Children.Add(mainBtn);
        btnRow.Children.Add(stopBtn);
        footer.Children.Add(btnRow);
        DockPanel.SetDock(footer, Dock.Bottom);
        dock.Children.Add(footer);

        var ringHost = new Grid { Width = 206, Height = 206, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        ringHost.Children.Add(new Ellipse
        {
            Width = 192,
            Height = 192,
            Stroke = new SolidColorBrush(Color.FromArgb(80, 249, 219, 152)),
            StrokeThickness = 2.5,
            Fill = new RadialGradientBrush(Color.FromArgb(65, 183, 124, 235), Color.FromArgb(20, 67, 53, 91))
        });

        var arcCanvas = new Canvas { Width = 192, Height = 192 };
        arcCanvas.Children.Add(arcPath);
        ringHost.Children.Add(arcCanvas);

        var topLotus = ImmortalUi.LotusGlyph(20, goldTint: true);
        if (topLotus is FrameworkElement lfe)
        {
            lfe.VerticalAlignment = VerticalAlignment.Top;
            lfe.HorizontalAlignment = HorizontalAlignment.Center;
            lfe.Margin = new Thickness(0, -1, 0, 0);
        }
        ringHost.Children.Add(topLotus);

        var timeStack = new StackPanel { VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 30, 0, 0) };
        timeStack.Children.Add(timeText);
        timeStack.Children.Add(stateText);
        ringHost.Children.Add(timeStack);

        var chibi = new CharacterRenderer
        {
            Width = 78,
            Height = 88,
            VerticalAlignment = VerticalAlignment.Bottom,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 8),
            IsHitTestVisible = false
        };
        chibi.Equip(0, 0);
        chibi.Draw(Pose.Meditation, 1.0, false, false);
        ringHost.Children.Add(chibi);
        dock.Children.Add(ringHost);
        body.Children.Add(dock);

        tick.Tick += (_, _) => OnTick();
        Closing += (_, e) => { e.Cancel = true; Hide(); };
        Draw();
    }

    static BitmapImage? LoadMeditationSprite()
    {
        try
        {
            string path = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", "characters", "thanh-y", "sprites", "meditation.png");
            if (!File.Exists(path)) return null;
            var img = new BitmapImage();
            img.BeginInit();
            img.UriSource = new Uri(path, UriKind.Absolute);
            img.CacheOption = BitmapCacheOption.OnLoad;
            img.EndInit();
            img.Freeze();
            return img;
        }
        catch { return null; }
    }

    void SwitchTab(bool breakTab)
    {
        if (running || paused) return;
        isBreakTab = breakTab;
        tabFocus.Background = !isBreakTab ? ImmortalUi.PillBg : ImmortalUi.OutlineBg;
        tabFocus.BorderBrush = !isBreakTab ? ImmortalUi.GoldBrush : ImmortalUi.SubtleBorder;
        tabBreak.Background = isBreakTab ? ImmortalUi.PillBg : ImmortalUi.OutlineBg;
        tabBreak.BorderBrush = isBreakTab ? ImmortalUi.GoldBrush : ImmortalUi.SubtleBorder;
        remaining = TimeSpan.FromMinutes(isBreakTab ? breakMinutes : focusMinutes);
        Draw();
    }

    public void StartOrShow()
    {
        Show();
        Activate();
    }

    void ToggleStartPause()
    {
        if (running)
        {
            if (endUtc.HasValue)
            {
                var left = endUtc.Value - DateTime.UtcNow;
                remaining = left > TimeSpan.Zero ? left : TimeSpan.Zero;
            }
            running = false;
            paused = true;
            endUtc = null;
            tick.Stop();
            mainBtn.Content = "▶  Tiếp tục";
            RunningChanged?.Invoke(false);
            Draw();
            return;
        }

        if (!paused)
        {
            currentSessionId = Guid.NewGuid().ToString("N");
            remaining = TimeSpan.FromMinutes(isBreakTab ? breakMinutes : focusMinutes);
        }
        endUtc = DateTime.UtcNow + remaining;
        running = true;
        paused = false;
        focusDurBox.IsEnabled = false;
        breakDurBox.IsEnabled = false;
        stopBtn.IsEnabled = true;
        mainBtn.Content = "⏸  Tạm dừng";
        tick.Start();
        RunningChanged?.Invoke(!isBreakTab);
        Draw();
    }

    void StopSession()
    {
        running = false;
        paused = false;
        endUtc = null;
        tick.Stop();
        remaining = TimeSpan.FromMinutes(isBreakTab ? breakMinutes : focusMinutes);
        focusDurBox.IsEnabled = true;
        breakDurBox.IsEnabled = true;
        stopBtn.IsEnabled = false;
        mainBtn.Content = "▶  Bắt đầu";
        RunningChanged?.Invoke(false);
        Draw();
    }

    void OnTick()
    {
        if (!running || !endUtc.HasValue) return;
        var left = endUtc.Value - DateTime.UtcNow;
        if (left <= TimeSpan.Zero)
        {
            remaining = TimeSpan.Zero;
            running = false;
            paused = false;
            endUtc = null;
            tick.Stop();
            focusDurBox.IsEnabled = true;
            breakDurBox.IsEnabled = true;
            stopBtn.IsEnabled = false;
            mainBtn.Content = "▶  Bắt đầu";
            bool wasBreak = isBreakTab;
            int mins = wasBreak ? breakMinutes : focusMinutes;
            remaining = TimeSpan.FromMinutes(mins);
            Draw();
            RunningChanged?.Invoke(false);
            if (!wasBreak)
            {
                int reward = Math.Max(5, mins);
                SessionCompleted?.Invoke(currentSessionId, mins, reward);
            }
            return;
        }
        remaining = left;
        if (IsVisible && WindowState != WindowState.Minimized)
            Draw();
    }

    void Draw()
    {
        int totalSec = Math.Max(1, (isBreakTab ? breakMinutes : focusMinutes) * 60);
        int remSec = (int)Math.Ceiling(Math.Max(0, remaining.TotalSeconds));
        timeText.Text = $"{remSec / 60:D2}:{remSec % 60:D2}";
        stateText.Text = running ? (isBreakTab ? "Đang nghỉ ngơi" : "Đang đả tọa...") : (paused ? "Đang tạm dừng" : "Sẵn sàng");

        double frac = Math.Clamp((double)remSec / totalSec, 0.001, 0.999);
        double angle = frac * 2 * Math.PI - Math.PI / 2;
        double r = 93, cx = 96, cy = 96;
        var end = new Point(cx + r * Math.Cos(angle), cy + r * Math.Sin(angle));
        var fig = new PathFigure { StartPoint = new Point(cx, cy - r) };
        fig.Segments.Add(new ArcSegment(end, new Size(r, r), 0, frac > 0.5, SweepDirection.Clockwise, true));
        arcPath.Data = new PathGeometry([fig]);
    }
}

internal sealed class AlarmRingingWindow : Window
{
    readonly TextBlock timeLabel = new() { FontSize = 24, FontWeight = FontWeights.Bold, Foreground = ImmortalUi.TextPrimary };
    readonly TextBlock msgLabel = new() { FontSize = 13, Foreground = ImmortalUi.MutedText, TextWrapping = TextWrapping.Wrap };
    public event Action? Dismissed;
    public event Action? Snoozed;

    public AlarmRingingWindow()
    {
        Width = 340;
        SizeToContent = SizeToContent.Height;
        ImmortalUi.CreateCard(this, "Đến giờ rồi!", out var body, panelKey: "ring");

        var info = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 14) };
        info.Children.Add(new TextBlock { Text = "🔔", FontSize = 28, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) });
        var texts = new StackPanel();
        texts.Children.Add(timeLabel);
        texts.Children.Add(msgLabel);
        info.Children.Add(texts);
        body.Children.Add(info);

        var btns = new Grid();
        btns.ColumnDefinitions.Add(new ColumnDefinition());
        btns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
        btns.ColumnDefinitions.Add(new ColumnDefinition());
        var bOff = ImmortalUi.PillButton("Tắt", false, (_, _) => { Hide(); Dismissed?.Invoke(); });
        var bSnooze = ImmortalUi.PillButton("Nhắc lại 5 phút", true, (_, _) => { Hide(); Snoozed?.Invoke(); });
        Grid.SetColumn(bSnooze, 2);
        btns.Children.Add(bOff);
        btns.Children.Add(bSnooze);
        body.Children.Add(btns);
        Closing += (_, e) => { e.Cancel = true; Hide(); Dismissed?.Invoke(); };
    }

    public void Ring(string time, string message, Rect workArea)
    {
        timeLabel.Text = time;
        msgLabel.Text = message;
        UpdateLayout();
        var dpi = VisualTreeHelper.GetDpi(this);
        Left = workArea.Right / dpi.DpiScaleX - (ActualWidth > 0 ? ActualWidth : Width) - 18;
        Top = workArea.Bottom / dpi.DpiScaleY - (ActualHeight > 0 ? ActualHeight : 170) - 18;
        Show();
        Activate();
    }
}

internal sealed class AlarmWindow : Window
{
    readonly StackPanel list = new();
    readonly TextBlock statusText = new() { FontSize = 11.5, Foreground = ImmortalUi.MutedText, Margin = new Thickness(0, 0, 0, 8), TextWrapping = TextWrapping.Wrap };
    readonly ProductivityData data;
    readonly Action save;
    public event Action<AlarmItem>? TestRing;

    public AlarmWindow(ProductivityData data, Action save)
    {
        this.data = data;
        this.save = save;
        Width = 400;
        Height = 545;
        MinWidth = 320;
        ImmortalUi.CreateCard(this, "Linh Chung", out var body, panelKey: "alarm");

        var dock = new DockPanel { Height = 422 };
        DockPanel.SetDock(statusText, Dock.Top);
        dock.Children.Add(statusText);

        var footer = new StackPanel { Margin = new Thickness(0, 6, 0, 2) };
        footer.Children.Add(ImmortalUi.LotusDivider());
        var btnRow = new Grid { Margin = new Thickness(0, 6, 0, 0) };
        btnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        btnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
        btnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var addBtn = ImmortalUi.PillButton("+ Báo thức", true, (_, _) => OpenAlarmDialog(null), 22);
        addBtn.Height = 44;
        addBtn.FontSize = 14.5;
        var testBtn = ImmortalUi.PillButton("🔔 Thử", false, (_, _) =>
        {
            var first = data.Alarms.FirstOrDefault() ?? new AlarmItem { Time = DateTime.Now.ToString("HH:mm"), Label = "Thử chuông báo thức" };
            TestRing?.Invoke(first);
        }, 22);
        testBtn.Height = 44;
        Grid.SetColumn(testBtn, 2);
        btnRow.Children.Add(addBtn);
        btnRow.Children.Add(testBtn);
        footer.Children.Add(btnRow);
        DockPanel.SetDock(footer, Dock.Bottom);
        dock.Children.Add(footer);

        dock.Children.Add(new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = list });
        body.Children.Add(dock);

        Closing += (_, e) => { e.Cancel = true; Hide(); };
        Render();
    }

    public void SetQuietStatus(bool quiet, string? missedNote = null)
    {
        var parts = new List<string>();
        if (quiet) parts.Add("Đang bật Yên tĩnh (tắt âm chuông).");
        if (!string.IsNullOrEmpty(missedNote)) parts.Add(missedNote);
        parts.Add("Hoạt động khi ứng dụng đang mở.");
        statusText.Text = string.Join(" ", parts);
    }

    void OpenAlarmDialog(AlarmItem? existing)
    {
        var dlg = new Window
        {
            Owner = this,
            Width = 350,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Topmost = Topmost
        };
        ImmortalUi.CreateCard(dlg, existing == null ? "Thêm báo thức" : "Chỉnh sửa báo thức", out var body);

        var timeBox = new TextBox { Text = existing?.Time ?? "07:00", Margin = new Thickness(0, 4, 0, 10) };
        var labelBox = new TextBox { Text = existing?.Label ?? "", Margin = new Thickness(0, 4, 0, 10) };
        var repeatBox = new ComboBox
        {
            ItemsSource = new[] { "Hằng ngày", "Thứ 2 – Thứ 6", "Một lần" },
            SelectedIndex = existing == null ? 0 : (existing.DaysMask == 0b1111111 ? 0 : existing.DaysMask == 0b0111110 ? 1 : 2),
            Margin = new Thickness(0, 4, 0, 10)
        };
        var errText = new TextBlock { Foreground = new SolidColorBrush(Color.FromRgb(255, 197, 203)), FontSize = 12, Visibility = Visibility.Collapsed, Margin = new Thickness(0, 0, 0, 8) };

        body.Children.Add(new TextBlock { Text = "Giờ (HH:mm)", Foreground = ImmortalUi.MutedText, FontSize = 12.5 });
        body.Children.Add(timeBox);
        body.Children.Add(new TextBlock { Text = "Nhãn nhắc nhở", Foreground = ImmortalUi.MutedText, FontSize = 12.5 });
        body.Children.Add(labelBox);
        body.Children.Add(new TextBlock { Text = "Lặp lại", Foreground = ImmortalUi.MutedText, FontSize = 12.5 });
        body.Children.Add(repeatBox);
        body.Children.Add(errText);

        var row = new Grid();
        row.ColumnDefinitions.Add(new ColumnDefinition());
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
        row.ColumnDefinitions.Add(new ColumnDefinition());
        var cancel = ImmortalUi.PillButton("Hủy", false, (_, _) => dlg.Close());
        var saveBtn = ImmortalUi.PillButton("Lưu", true, (_, _) =>
        {
            if (!TimeSpan.TryParseExact(timeBox.Text.Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out var ts))
            {
                errText.Text = "Giờ không hợp lệ (định dạng HH:mm, ví dụ 07:00).";
                errText.Visibility = Visibility.Visible;
                return;
            }
            string lbl = string.IsNullOrWhiteSpace(labelBox.Text) ? "Báo thức" : labelBox.Text.Trim();
            (string dLabel, int mask) = repeatBox.SelectedIndex switch
            {
                0 => ("Hằng ngày", 0b1111111),
                1 => ("T2 – T6", 0b0111110),
                _ => ("Một lần", 0)
            };
            if (existing == null)
            {
                data.Alarms.Add(new AlarmItem
                {
                    Time = $"{ts.Hours:D2}:{ts.Minutes:D2}",
                    Label = lbl,
                    DaysLabel = dLabel,
                    DaysMask = mask,
                    Enabled = true
                });
            }
            else
            {
                existing.Time = $"{ts.Hours:D2}:{ts.Minutes:D2}";
                existing.Label = lbl;
                existing.DaysLabel = dLabel;
                existing.DaysMask = mask;
            }
            save();
            Render();
            dlg.Close();
        });
        Grid.SetColumn(saveBtn, 2);
        row.Children.Add(cancel);
        row.Children.Add(saveBtn);
        body.Children.Add(row);
        dlg.ShowDialog();
    }

    public void Render()
    {
        if (string.IsNullOrEmpty(statusText.Text))
            SetQuietStatus(false);

        list.Children.Clear();
        foreach (var alarm in data.Alarms.OrderBy(a => a.Time))
        {
            var card = new Border
            {
                Background = ImmortalUi.ItemBg,
                BorderBrush = ImmortalUi.SubtleBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                MinHeight = 56,
                Padding = new Thickness(14, 10, 12, 10),
                Margin = new Thickness(0, 0, 0, 10)
            };
            var dp = new DockPanel();

            var del = new Button { Content = "✕", Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = ImmortalUi.MutedText, Cursor = Cursors.Hand, Margin = new Thickness(6, 0, 0, 0), ToolTip = "Xóa báo thức" };
            AutomationProperties.SetName(del, $"Xóa báo thức {alarm.Time}");
            del.Click += (_, _) =>
            {
                if (ImmortalUi.Confirm(this, "Xóa báo thức", $"Bạn có chắc muốn xóa báo thức {alarm.Time} ({alarm.Label})?"))
                {
                    data.Alarms.Remove(alarm);
                    save();
                    Render();
                }
            };
            DockPanel.SetDock(del, Dock.Right);
            dp.Children.Add(del);

            var edit = new Button { Content = "✎", Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = ImmortalUi.GoldText, Cursor = Cursors.Hand, Margin = new Thickness(6, 0, 2, 0), ToolTip = "Sửa báo thức" };
            AutomationProperties.SetName(edit, $"Sửa báo thức {alarm.Time}");
            edit.Click += (_, _) => OpenAlarmDialog(alarm);
            DockPanel.SetDock(edit, Dock.Right);
            dp.Children.Add(edit);

            var sw = ImmortalUi.ToggleSwitch(alarm.Enabled, $"Bật/tắt báo thức {alarm.Time}", on =>
            {
                alarm.Enabled = on;
                save();
            });
            DockPanel.SetDock(sw, Dock.Right);
            dp.Children.Add(sw);

            var bell = new TextBlock { Text = "⏰", FontSize = 18, Foreground = ImmortalUi.GoldText, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
            DockPanel.SetDock(bell, Dock.Left);
            dp.Children.Add(bell);

            var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var top = new StackPanel { Orientation = Orientation.Horizontal };
            top.Children.Add(new TextBlock { Text = alarm.Time, FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = ImmortalUi.TextPrimary, Margin = new Thickness(0, 0, 8, 0) });
            top.Children.Add(new TextBlock { Text = alarm.Label, FontSize = 13.5, Foreground = ImmortalUi.TextPrimary, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 120, ToolTip = alarm.Label });
            info.Children.Add(top);

            var pill = new Border
            {
                Background = ImmortalUi.OutlineBg,
                BorderBrush = ImmortalUi.GoldBrush,
                BorderThickness = new Thickness(0.8),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(7, 1, 7, 1),
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 4, 0, 0),
                Child = new TextBlock { Text = alarm.DaysLabel, FontSize = 11, Foreground = ImmortalUi.GoldText }
            };
            info.Children.Add(pill);

            dp.Children.Add(info);
            card.Child = dp;
            list.Children.Add(card);
        }

        if (list.Children.Count == 0)
        {
            list.Children.Add(new Border
            {
                Background = ImmortalUi.OutlineBg,
                BorderBrush = ImmortalUi.SubtleBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(14, 16, 14, 16),
                Child = new TextBlock
                {
                    Text = "Chưa có báo thức nào.\nNhấn \"+ Báo thức\" bên dưới để thêm.",
                    Foreground = ImmortalUi.MutedText,
                    FontSize = 13,
                    TextAlignment = TextAlignment.Center,
                    TextWrapping = TextWrapping.Wrap
                }
            });
        }
    }
}
#endif
