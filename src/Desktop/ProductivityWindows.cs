#if NET10_0_OR_GREATER
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace TienLinh;

internal sealed class CalendarWindow : Window
{
    readonly Grid weekStrip = new();
    readonly StackPanel schedList = new();
    readonly TextBlock headerDateText = new() { Foreground = ImmortalUi.GoldText, FontSize = 12.5, HorizontalAlignment = HorizontalAlignment.Right };
    readonly ProductivityData data;
    readonly Action save;
    public event Action? ScheduleChanged;
    DateTime selectedDate = DateTime.Today;

    public CalendarWindow(ProductivityData data, Action save)
    {
        this.data = data;
        this.save = save;
        Width = 400;
        Height = 545;
        MinWidth = 320;
        ImmortalUi.CreateCard(this, "Linh Lịch", out var body, panelKey: "calendar");

        var dock = new DockPanel { Height = 422 };
        headerDateText.Margin = new Thickness(0, -2, 0, 10);
        DockPanel.SetDock(headerDateText, Dock.Top);
        dock.Children.Add(headerDateText);

        var weekRow = new Grid { Margin = new Thickness(0, 0, 0, 14) };
        weekRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        weekRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        weekRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var prev = new Button { Content = "‹", Foreground = ImmortalUi.GoldText, Background = Brushes.Transparent, BorderThickness = new Thickness(0), FontSize = 20, Padding = new Thickness(6, 0, 6, 2), Cursor = Cursors.Hand, ToolTip = "Tuần trước" };
        AutomationProperties.SetName(prev, "Tuần trước");
        prev.Click += (_, _) => { selectedDate = selectedDate.AddDays(-7); Render(); };

        var next = new Button { Content = "›", Foreground = ImmortalUi.GoldText, Background = Brushes.Transparent, BorderThickness = new Thickness(0), FontSize = 20, Padding = new Thickness(6, 0, 6, 2), Cursor = Cursors.Hand, ToolTip = "Tuần sau" };
        AutomationProperties.SetName(next, "Tuần sau");
        next.Click += (_, _) => { selectedDate = selectedDate.AddDays(7); Render(); };

        for (int i = 0; i < 7; i++) weekStrip.ColumnDefinitions.Add(new ColumnDefinition());
        Grid.SetColumn(weekStrip, 1);
        Grid.SetColumn(next, 2);
        weekRow.Children.Add(prev);
        weekRow.Children.Add(weekStrip);
        weekRow.Children.Add(next);
        DockPanel.SetDock(weekRow, Dock.Top);
        dock.Children.Add(weekRow);

        var footer = new StackPanel { Margin = new Thickness(0, 6, 0, 2) };
        footer.Children.Add(ImmortalUi.LotusDivider());
        var addBtn = ImmortalUi.PillButton("+ Thêm lịch", true, (_, _) => OpenScheduleDialog(null), 22);
        addBtn.Width = 220;
        addBtn.Height = 44;
        addBtn.FontSize = 14.5;
        addBtn.HorizontalAlignment = HorizontalAlignment.Center;
        addBtn.Margin = new Thickness(0, 6, 0, 0);
        if (!ImmortalUi.UseOpaqueFallback)
            addBtn.Effect = new DropShadowEffect { Color = Color.FromRgb(166, 118, 255), BlurRadius = 14, ShadowDepth = 0, Opacity = 0.55 };
        footer.Children.Add(addBtn);
        DockPanel.SetDock(footer, Dock.Bottom);
        dock.Children.Add(footer);

        dock.Children.Add(new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = schedList });
        body.Children.Add(dock);

        Closing += (_, e) => { e.Cancel = true; Hide(); };
        Render();
    }

    static string FormatViDate(DateTime d)
    {
        string day = d.DayOfWeek switch
        {
            DayOfWeek.Monday => "Thứ Hai",
            DayOfWeek.Tuesday => "Thứ Ba",
            DayOfWeek.Wednesday => "Thứ Tư",
            DayOfWeek.Thursday => "Thứ Năm",
            DayOfWeek.Friday => "Thứ Sáu",
            DayOfWeek.Saturday => "Thứ Bảy",
            _ => "Chủ Nhật"
        };
        return $"{day}, {d:dd/MM}";
    }

    void OpenScheduleDialog(ScheduleItem? existing)
    {
        var dlg = new Window
        {
            Owner = this,
            Width = 360,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Topmost = Topmost
        };
        ImmortalUi.CreateCard(dlg, existing == null ? "Thêm lịch" : "Chỉnh sửa lịch", out var body);

        var titleBox = new TextBox { Text = existing?.Title ?? "", Margin = new Thickness(0, 4, 0, 10) };
        DateTime initDate = existing != null && DateTime.TryParseExact(existing.DateYmd, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDt)
            ? parsedDt : selectedDate;
        TimeSpan initTime = existing != null && TimeSpan.TryParseExact(existing.Time, @"hh\:mm", CultureInfo.InvariantCulture, out var parsedTs)
            ? parsedTs : new TimeSpan(8, 0, 0);
        TimeSpan initRem = existing != null && !string.IsNullOrWhiteSpace(existing.ReminderTime) && TimeSpan.TryParseExact(existing.ReminderTime, @"hh\:mm", CultureInfo.InvariantCulture, out var parsedRem)
            ? parsedRem : initTime;

        var dateRow = ImmortalUi.DatePickerRow(initDate, out var getDate);
        var timeRow = ImmortalUi.TimePickerRow(initTime.Hours, initTime.Minutes, out var getStartTime);
        var remMode = new ComboBox
        {
            ItemsSource = new[] { "Không nhắc", "Đúng giờ bắt đầu", "Trước 5 phút", "Trước 15 phút", "Trước 30 phút", "Chọn giờ riêng..." },
            Margin = new Thickness(0, 4, 0, 6)
        };
        var remCustomRow = ImmortalUi.TimePickerRow(initRem.Hours, initRem.Minutes, out var getRemTime);
        if (existing == null || string.IsNullOrWhiteSpace(existing.ReminderTime))
        {
            remMode.SelectedIndex = 0;
            remCustomRow.Visibility = Visibility.Collapsed;
        }
        else if (initRem == initTime) { remMode.SelectedIndex = 1; remCustomRow.Visibility = Visibility.Collapsed; }
        else if (initRem == initTime - TimeSpan.FromMinutes(5)) { remMode.SelectedIndex = 2; remCustomRow.Visibility = Visibility.Collapsed; }
        else if (initRem == initTime - TimeSpan.FromMinutes(15)) { remMode.SelectedIndex = 3; remCustomRow.Visibility = Visibility.Collapsed; }
        else if (initRem == initTime - TimeSpan.FromMinutes(30)) { remMode.SelectedIndex = 4; remCustomRow.Visibility = Visibility.Collapsed; }
        else { remMode.SelectedIndex = 5; remCustomRow.Visibility = Visibility.Visible; }
        remMode.SelectionChanged += (_, _) => remCustomRow.Visibility = remMode.SelectedIndex == 5 ? Visibility.Visible : Visibility.Collapsed;

        var errText = new TextBlock { Foreground = new SolidColorBrush(Color.FromRgb(255, 197, 203)), FontSize = 12, TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed, Margin = new Thickness(0, 0, 0, 8) };

        void Label(string text) => body.Children.Add(new TextBlock { Text = text, Foreground = ImmortalUi.MutedText, FontSize = 12.5 });
        Label("Tiêu đề");
        body.Children.Add(titleBox);
        Label("Ngày");
        body.Children.Add(dateRow);
        Label("Giờ bắt đầu");
        body.Children.Add(timeRow);
        Label("Nhắc lịch");
        body.Children.Add(remMode);
        body.Children.Add(remCustomRow);
        body.Children.Add(errText);

        var btnRow = new Grid();
        btnRow.ColumnDefinitions.Add(new ColumnDefinition());
        btnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
        btnRow.ColumnDefinitions.Add(new ColumnDefinition());
        if (existing != null)
        {
            btnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            btnRow.ColumnDefinitions.Add(new ColumnDefinition());
        }

        var cancelBtn = ImmortalUi.PillButton("Hủy", false, (_, _) => dlg.Close());
        var saveBtn = ImmortalUi.PillButton("Lưu", true, (_, _) =>
        {
            string t = titleBox.Text.Trim();
            if (string.IsNullOrEmpty(t))
            {
                errText.Text = "Vui lòng nhập tiêu đề lịch.";
                errText.Visibility = Visibility.Visible;
                return;
            }
            var dt = getDate();
            var ts = getStartTime();
            TimeSpan? rts = remMode.SelectedIndex switch
            {
                1 => ts,
                2 => ts - TimeSpan.FromMinutes(5),
                3 => ts - TimeSpan.FromMinutes(15),
                4 => ts - TimeSpan.FromMinutes(30),
                5 => getRemTime(),
                _ => null
            };
            if (rts is TimeSpan rVal && rVal < TimeSpan.Zero) rVal += TimeSpan.FromHours(24);
            string? rem = rts is TimeSpan validRem ? $"{validRem.Hours:D2}:{validRem.Minutes:D2}" : null;

            if (existing == null)
            {
                data.Schedules.Add(new ScheduleItem
                {
                    DateYmd = dt.ToString("yyyy-MM-dd"),
                    Time = $"{ts.Hours:D2}:{ts.Minutes:D2}",
                    ReminderTime = rem,
                    Icon = "📌",
                    Title = t
                });
            }
            else
            {
                existing.Title = t;
                existing.DateYmd = dt.ToString("yyyy-MM-dd");
                existing.Time = $"{ts.Hours:D2}:{ts.Minutes:D2}";
                existing.ReminderTime = rem;
            }
            selectedDate = dt.Date;
            save();
            Render();
            ScheduleChanged?.Invoke();
            dlg.Close();
        });

        Grid.SetColumn(saveBtn, 2);
        btnRow.Children.Add(cancelBtn);
        btnRow.Children.Add(saveBtn);

        if (existing != null)
        {
            var delBtn = ImmortalUi.PillButton("Xóa", false, (_, _) =>
            {
                if (ImmortalUi.Confirm(dlg, "Xóa lịch", $"Bạn có chắc muốn xóa \"{existing.Title}\"?"))
                {
                    data.Schedules.Remove(existing);
                    save();
                    Render();
                    dlg.Close();
                }
            });
            Grid.SetColumn(delBtn, 4);
            btnRow.Children.Add(delBtn);
        }

        body.Children.Add(btnRow);
        dlg.ShowDialog();
    }

    public int TodayCount => data.Schedules.Count(s => s.DateYmd == DateTime.Today.ToString("yyyy-MM-dd"));

    public void Render()
    {
        headerDateText.Text = FormatViDate(selectedDate);
        weekStrip.Children.Clear();
        int diff = ((int)selectedDate.DayOfWeek + 6) % 7;
        var monday = selectedDate.AddDays(-diff);
        string[] names = ["T2", "T3", "T4", "T5", "T6", "T7", "CN"];
        for (int i = 0; i < 7; i++)
        {
            var d = monday.AddDays(i);
            bool active = d.Date == selectedDate.Date;
            var b = new Button
            {
                Content = $"{names[i]}\n{d:dd/MM}",
                Foreground = ImmortalUi.TextPrimary,
                Background = active ? ImmortalUi.PillBg : ImmortalUi.ItemBg,
                BorderBrush = active ? ImmortalUi.GoldBrush : ImmortalUi.SubtleBorder,
                BorderThickness = new Thickness(active ? 1.3 : 0.8),
                Padding = new Thickness(2, 6, 2, 6),
                Margin = new Thickness(2, 0, 2, 0),
                FontSize = 11,
                FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal,
                Cursor = Cursors.Hand,
                ToolTip = FormatViDate(d)
            };
            b.Template = (ControlTemplate)System.Windows.Markup.XamlReader.Parse("""
                <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                                 xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                                 TargetType="Button">
                    <Border x:Name="Bd" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}"
                            BorderThickness="{TemplateBinding BorderThickness}" CornerRadius="10" Padding="{TemplateBinding Padding}">
                        <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property="IsMouseOver" Value="True">
                            <Setter TargetName="Bd" Property="BorderBrush" Value="#FFF9DB98"/>
                            <Setter TargetName="Bd" Property="Opacity" Value="0.92"/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
                """);
            if (active && !ImmortalUi.UseOpaqueFallback)
                b.Effect = new DropShadowEffect { Color = Color.FromRgb(255, 224, 140), BlurRadius = 10, ShadowDepth = 0, Opacity = 0.6 };
            b.Click += (_, _) => { selectedDate = d; Render(); };
            Grid.SetColumn(b, i);
            weekStrip.Children.Add(b);
        }

        string ymd = selectedDate.ToString("yyyy-MM-dd");
        schedList.Children.Clear();
        foreach (var s in data.Schedules.Where(x => x.DateYmd == ymd).OrderBy(x => x.Time))
        {
            var row = new Border
            {
                Background = ImmortalUi.ItemBg,
                BorderBrush = ImmortalUi.SubtleBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                MinHeight = 48,
                Padding = new Thickness(14, 10, 12, 10),
                Margin = new Thickness(0, 0, 0, 10),
                Cursor = Cursors.Hand,
                ToolTip = string.IsNullOrEmpty(s.ReminderTime) ? $"{s.Time} • {s.Title} (Nhấn để sửa)" : $"{s.Time} • {s.Title} (Nhắc {s.ReminderTime})"
            };
            row.MouseLeftButtonUp += (_, _) => OpenScheduleDialog(s);

            var dp = new DockPanel();
            var editIcon = new TextBlock { Text = "✎", Foreground = ImmortalUi.GoldText, FontSize = 13, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
            DockPanel.SetDock(editIcon, Dock.Right);
            dp.Children.Add(editIcon);

            var info = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            info.Children.Add(new TextBlock { Text = s.Icon, FontSize = 14, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center });
            info.Children.Add(new TextBlock { Text = s.Time, Foreground = ImmortalUi.GoldText, FontWeight = FontWeights.SemiBold, FontSize = 14, VerticalAlignment = VerticalAlignment.Center });
            info.Children.Add(new TextBlock { Text = "  |  ", Foreground = ImmortalUi.SubtleBorder, FontSize = 14, VerticalAlignment = VerticalAlignment.Center });
            info.Children.Add(new TextBlock { Text = s.Title, Foreground = ImmortalUi.TextPrimary, FontSize = 14, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 220, VerticalAlignment = VerticalAlignment.Center });
            dp.Children.Add(info);
            row.Child = dp;
            schedList.Children.Add(row);
        }

        if (schedList.Children.Count == 0)
        {
            schedList.Children.Add(new Border
            {
                Background = ImmortalUi.OutlineBg,
                BorderBrush = ImmortalUi.SubtleBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(14, 16, 14, 16),
                Child = new TextBlock
                {
                    Text = "Chưa có lịch trong ngày này.\nNhấn \"+ Thêm lịch\" bên dưới để tạo mới.",
                    Foreground = ImmortalUi.MutedText,
                    FontSize = 13,
                    TextAlignment = TextAlignment.Center,
                    TextWrapping = TextWrapping.Wrap
                }
            });
        }
    }
}

internal sealed class TasksWindow : Window
{
    readonly TextBlock summaryText = new() { FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = ImmortalUi.TextPrimary, VerticalAlignment = VerticalAlignment.Center };
    readonly Border progressFill = new()
    {
        Height = 13,
        CornerRadius = new CornerRadius(6.5),
        HorizontalAlignment = HorizontalAlignment.Left,
        Background = new LinearGradientBrush(Color.FromRgb(186, 134, 245), Color.FromRgb(224, 178, 255), 0),
        Effect = new DropShadowEffect { Color = Color.FromRgb(196, 146, 255), BlurRadius = 8, ShadowDepth = 0, Opacity = 0.6 }
    };
    readonly Border progressTrack;
    readonly StackPanel taskList = new();
    readonly ProductivityData data;
    readonly Action save;
    public event Action<DailyTaskItem>? TaskRewarded;

    public TasksWindow(ProductivityData data, Action save)
    {
        this.data = data;
        this.save = save;
        Width = 400;
        Height = 545;
        MinWidth = 320;
        ImmortalUi.CreateCard(this, "Việc hôm nay", out var body, panelKey: "tasks");

        // Replace StackPanel body stretch with DockPanel so footer stays anchored at bottom (0.75 aspect ratio)
        var dock = new DockPanel { Height = 422 };

        var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 10) };
        head.Children.Add(new TextBlock { Text = "☑", Foreground = ImmortalUi.GoldText, FontSize = 18, Margin = new Thickness(0, 0, 9, 0), VerticalAlignment = VerticalAlignment.Center });
        head.Children.Add(summaryText);
        DockPanel.SetDock(head, Dock.Top);
        dock.Children.Add(head);

        progressTrack = new Border
        {
            Height = 15,
            CornerRadius = new CornerRadius(7.5),
            Background = new SolidColorBrush(Color.FromArgb(65, 42, 32, 70)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(145, 210, 180, 255)),
            BorderThickness = new Thickness(1),
            Margin = new Thickness(0, 0, 0, 18),
            ClipToBounds = true,
            Child = progressFill
        };
        DockPanel.SetDock(progressTrack, Dock.Top);
        dock.Children.Add(progressTrack);

        var footer = new StackPanel { Margin = new Thickness(0, 6, 0, 2) };
        footer.Children.Add(ImmortalUi.LotusDivider());
        var addBtn = ImmortalUi.PillButton("+ Thêm việc", true, (_, _) => OpenTaskDialog(null), 22);
        addBtn.Width = 220;
        addBtn.Height = 44;
        addBtn.FontSize = 14.5;
        addBtn.HorizontalAlignment = HorizontalAlignment.Center;
        addBtn.Margin = new Thickness(0, 6, 0, 0);
        if (!ImmortalUi.UseOpaqueFallback)
            addBtn.Effect = new DropShadowEffect { Color = Color.FromRgb(166, 118, 255), BlurRadius = 14, ShadowDepth = 0, Opacity = 0.55 };
        footer.Children.Add(addBtn);
        DockPanel.SetDock(footer, Dock.Bottom);
        dock.Children.Add(footer);

        dock.Children.Add(new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = taskList });
        body.Children.Add(dock);

        Closing += (_, e) => { e.Cancel = true; Hide(); };
        Render();
    }

    void OpenTaskDialog(DailyTaskItem? existing)
    {
        var dlg = new Window
        {
            Owner = this,
            Width = 340,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Topmost = Topmost
        };
        ImmortalUi.CreateCard(dlg, existing == null ? "Thêm việc" : "Chỉnh sửa việc", out var body);

        body.Children.Add(new TextBlock { Text = "Nội dung công việc", Foreground = ImmortalUi.MutedText, FontSize = 12.5 });
        var titleBox = new TextBox { Text = existing?.Title ?? "", Margin = new Thickness(0, 4, 0, 10) };
        body.Children.Add(titleBox);

        var prioChk = new CheckBox { Content = "Đánh dấu Ưu tiên", IsChecked = existing?.Priority ?? false, Margin = new Thickness(0, 2, 0, 10) };
        body.Children.Add(prioChk);

        var errText = new TextBlock { Foreground = new SolidColorBrush(Color.FromRgb(255, 197, 203)), FontSize = 12, Visibility = Visibility.Collapsed, Margin = new Thickness(0, 0, 0, 8) };
        body.Children.Add(errText);

        var row = new Grid();
        row.ColumnDefinitions.Add(new ColumnDefinition());
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
        row.ColumnDefinitions.Add(new ColumnDefinition());
        var cancel = ImmortalUi.PillButton("Hủy", false, (_, _) => dlg.Close());
        var saveBtn = ImmortalUi.PillButton("Lưu", true, (_, _) =>
        {
            string t = titleBox.Text.Trim();
            if (string.IsNullOrEmpty(t))
            {
                errText.Text = "Vui lòng nhập nội dung việc cần làm.";
                errText.Visibility = Visibility.Visible;
                return;
            }
            if (existing == null)
            {
                data.DailyTasks.Add(new DailyTaskItem
                {
                    DateYmd = DateTime.Today.ToString("yyyy-MM-dd"),
                    Title = t,
                    Priority = prioChk.IsChecked == true,
                    Done = false
                });
            }
            else
            {
                existing.Title = t;
                existing.Priority = prioChk.IsChecked == true;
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
        string today = DateTime.Today.ToString("yyyy-MM-dd");
        var items = data.DailyTasks.Where(t => t.DateYmd == today).OrderByDescending(t => t.Priority).ToList();
        int done = items.Count(t => t.Done);
        int total = items.Count;
        summaryText.Text = $"{done}/{total} hoàn thành";
        double trackW = progressTrack.ActualWidth > 0 ? progressTrack.ActualWidth - 2 : 338;
        progressFill.Width = total == 0 ? 0 : Math.Max(done > 0 ? 18 : 0, trackW * done / total);

        taskList.Children.Clear();
        foreach (var t in items)
        {
            var card = new Border
            {
                Background = ImmortalUi.ItemBg,
                BorderBrush = ImmortalUi.SubtleBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                MinHeight = 50,
                Padding = new Thickness(14, 10, 12, 10),
                Margin = new Thickness(0, 0, 0, 11)
            };
            var dp = new DockPanel();

            var delBtn = new Button
            {
                Content = "✕",
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = ImmortalUi.MutedText,
                Cursor = Cursors.Hand,
                Padding = new Thickness(6, 2, 4, 2),
                ToolTip = "Xóa việc"
            };
            AutomationProperties.SetName(delBtn, $"Xóa {t.Title}");
            delBtn.Click += (_, _) =>
            {
                if (ImmortalUi.Confirm(this, "Xóa công việc", $"Bạn có chắc muốn xóa \"{t.Title}\"?"))
                {
                    data.DailyTasks.Remove(t);
                    save();
                    Render();
                }
            };
            DockPanel.SetDock(delBtn, Dock.Right);
            dp.Children.Add(delBtn);

            var editBtn = new Button
            {
                Content = "✎",
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = ImmortalUi.GoldText,
                Cursor = Cursors.Hand,
                Padding = new Thickness(6, 2, 6, 2),
                ToolTip = "Sửa việc"
            };
            AutomationProperties.SetName(editBtn, $"Sửa {t.Title}");
            editBtn.Click += (_, _) => OpenTaskDialog(t);
            DockPanel.SetDock(editBtn, Dock.Right);
            dp.Children.Add(editBtn);

            if (t.Priority)
            {
                var badge = new Border
                {
                    BorderBrush = ImmortalUi.GoldBrush,
                    BorderThickness = new Thickness(1),
                    Background = ImmortalUi.OutlineBg,
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(8, 2, 8, 2),
                    Margin = new Thickness(6, 0, 4, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = new TextBlock { Text = "Ưu tiên", Foreground = ImmortalUi.GoldText, FontSize = 11.5, FontWeight = FontWeights.SemiBold }
                };
                DockPanel.SetDock(badge, Dock.Right);
                dp.Children.Add(badge);
            }

            var cb = new CheckBox
            {
                IsChecked = t.Done,
                Content = new TextBlock
                {
                    Text = t.Title,
                    FontSize = 15,
                    Foreground = ImmortalUi.TextPrimary,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    MaxWidth = 175,
                    ToolTip = t.Title
                },
                VerticalAlignment = VerticalAlignment.Center
            };
            cb.Checked += (_, _) =>
            {
                t.Done = true;
                if (data.TryGrantTaskReward(t, 5, DateTime.Today))
                    TaskRewarded?.Invoke(t);
                save();
                Render();
            };
            cb.Unchecked += (_, _) =>
            {
                t.Done = false;
                save();
                Render();
            };
            dp.Children.Add(cb);
            card.Child = dp;
            taskList.Children.Add(card);
        }

        if (items.Count == 0)
        {
            taskList.Children.Add(new Border
            {
                Background = ImmortalUi.OutlineBg,
                BorderBrush = ImmortalUi.SubtleBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(14, 16, 14, 16),
                Child = new TextBlock
                {
                    Text = "Chưa có việc nào hôm nay.\nNhấn \"+ Thêm việc\" bên dưới để bắt đầu.",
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
