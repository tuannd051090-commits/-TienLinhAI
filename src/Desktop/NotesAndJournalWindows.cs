#if NET10_0_OR_GREATER
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TienLinh;

internal sealed class NotesWindow : Window
{
    readonly ComboBox notePicker = new();
    readonly TextBox titleBox = new() { FontSize = 14, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 8, 0) };
    readonly Button pinBtn = new() { Content = "📌", Width = 34, Height = 34, Background = Brushes.Transparent, BorderThickness = new Thickness(1), BorderBrush = ImmortalUi.SubtleBorder, Foreground = ImmortalUi.GoldText, Cursor = Cursors.Hand, ToolTip = "Ghim / bỏ ghim ghi chú" };
    readonly TextBox editor = new()
    {
        AcceptsReturn = true,
        TextWrapping = TextWrapping.Wrap,
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        FontSize = 14,
        VerticalContentAlignment = VerticalAlignment.Top
    };
    readonly TextBlock statusText = new() { Text = "Đã lưu cục bộ", FontSize = 11.5, Foreground = ImmortalUi.MutedText, Margin = new Thickness(0, 6, 0, 0) };
    readonly ProductivityData data;
    readonly Action save;
    bool suppressEvents;
    public event Action? NoteTyping;
    public event Action? NoteSaved;
    public event Action<string>? NoteSaveFailed;

    public NotesWindow(ProductivityData data, Action save)
    {
        this.data = data;
        this.save = save;
        data.EnsureNotesMigrated();

        Width = 400;
        Height = 545;
        MinWidth = 320;
        ImmortalUi.CreateCard(this, "Ghi chú", out var body, panelKey: "notes");

        var dock = new DockPanel { Height = 422 };

        // Note selector + New + Delete
        var nav = new Grid { Margin = new Thickness(0, 0, 0, 10) };
        nav.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        nav.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
        nav.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        nav.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
        nav.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        notePicker.SelectionChanged += (_, _) =>
        {
            if (suppressEvents || notePicker.SelectedValue is not string id) return;
            CommitCurrentToModel();
            data.SelectedNoteId = id;
            save();
            LoadSelectedNote();
        };
        var newBtn = ImmortalUi.PillButton("+ Mới", false, (_, _) =>
        {
            CommitCurrentToModel();
            var item = new NoteItem { Title = $"Ghi chú {data.Notes.Count + 1}", Content = "" };
            data.Notes.Add(item);
            data.SelectedNoteId = item.Id;
            save();
            RefreshPicker();
            LoadSelectedNote();
        }, 12);
        newBtn.MinHeight = 34;
        newBtn.Padding = new Thickness(10, 4, 10, 4);

        var delBtn = ImmortalUi.PillButton("✕", false, (_, _) =>
        {
            var cur = CurrentNote();
            if (cur == null) return;
            if (!ImmortalUi.Confirm(this, "Xóa ghi chú", $"Bạn có chắc muốn xóa \"{cur.Title}\"?")) return;
            data.Notes.Remove(cur);
            data.EnsureNotesMigrated();
            save();
            RefreshPicker();
            LoadSelectedNote();
        }, 12);
        delBtn.MinHeight = 34;
        delBtn.Padding = new Thickness(10, 4, 10, 4);
        delBtn.ToolTip = "Xóa ghi chú hiện tại";

        Grid.SetColumn(newBtn, 2);
        Grid.SetColumn(delBtn, 4);
        nav.Children.Add(notePicker);
        nav.Children.Add(newBtn);
        nav.Children.Add(delBtn);
        DockPanel.SetDock(nav, Dock.Top);
        dock.Children.Add(nav);

        // Pin + Title bar
        var titleRow = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
        pinBtn.Resources.Add(typeof(Border), new Style(typeof(Border)) { Setters = { new Setter(Border.CornerRadiusProperty, new CornerRadius(10)) } });
        pinBtn.Click += (_, _) =>
        {
            var cur = CurrentNote();
            if (cur == null) return;
            cur.Pinned = !cur.Pinned;
            CommitCurrentToModel();
            save();
            RefreshPicker();
            UpdatePinVisual(cur.Pinned);
        };
        DockPanel.SetDock(pinBtn, Dock.Right);
        titleRow.Children.Add(pinBtn);
        titleRow.Children.Add(titleBox);
        DockPanel.SetDock(titleRow, Dock.Top);
        dock.Children.Add(titleRow);

        var footer = new StackPanel { Margin = new Thickness(0, 4, 0, 2) };
        footer.Children.Add(statusText);
        footer.Children.Add(ImmortalUi.LotusDivider());
        var saveBtn = ImmortalUi.PillButton("💾  Lưu ghi chú", true, (_, _) =>
        {
            try
            {
                CommitCurrentToModel();
                save();
                RefreshPicker();
                statusText.Text = $"Đã lưu lúc {DateTime.Now:HH:mm:ss}";
                NoteSaved?.Invoke();
            }
            catch (Exception ex)
            {
                statusText.Text = "Lỗi lưu ghi chú";
                NoteSaveFailed?.Invoke(ex.Message);
            }
        }, 22);
        saveBtn.Width = 220;
        saveBtn.Height = 44;
        saveBtn.FontSize = 14.5;
        saveBtn.HorizontalAlignment = HorizontalAlignment.Center;
        saveBtn.Margin = new Thickness(0, 6, 0, 0);
        footer.Children.Add(saveBtn);
        DockPanel.SetDock(footer, Dock.Bottom);
        dock.Children.Add(footer);

        dock.Children.Add(editor);
        body.Children.Add(dock);

        titleBox.TextChanged += (_, _) => OnEdited();
        editor.TextChanged += (_, _) => OnEdited();
        Closing += (_, e) => { e.Cancel = true; CommitCurrentToModel(); save(); Hide(); };

        RefreshPicker();
        LoadSelectedNote();
    }

    NoteItem? CurrentNote() => data.Notes.FirstOrDefault(n => n.Id == data.SelectedNoteId) ?? data.Notes.FirstOrDefault();

    void OnEdited()
    {
        if (suppressEvents) return;
        CommitCurrentToModel();
        save();
        statusText.Text = "Đã lưu tự động (cục bộ)";
        NoteTyping?.Invoke();
    }

    void CommitCurrentToModel()
    {
        var cur = CurrentNote();
        if (cur == null) return;
        cur.Title = string.IsNullOrWhiteSpace(titleBox.Text) ? "Ghi chú không tiêu đề" : titleBox.Text.Trim();
        cur.Content = editor.Text ?? "";
        cur.UpdatedIso = DateTime.Now.ToString("o");
        data.NoteText = cur.Content;
    }

    sealed record NoteChoice(string Id, string Label)
    {
        public override string ToString() => Label;
    }

    void RefreshPicker()
    {
        suppressEvents = true;
        var ordered = data.Notes.OrderByDescending(n => n.Pinned).ThenByDescending(n => n.UpdatedIso).ToList();
        notePicker.ItemsSource = ordered.Select(n => new NoteChoice(n.Id, (n.Pinned ? "📌 " : "") + n.Title)).ToList();
        notePicker.DisplayMemberPath = nameof(NoteChoice.Label);
        notePicker.SelectedValuePath = nameof(NoteChoice.Id);
        notePicker.SelectedValue = data.SelectedNoteId;
        suppressEvents = false;
    }

    void LoadSelectedNote()
    {
        var cur = CurrentNote();
        if (cur == null) return;
        suppressEvents = true;
        titleBox.Text = cur.Title;
        editor.Text = cur.Content;
        UpdatePinVisual(cur.Pinned);
        suppressEvents = false;
    }

    void UpdatePinVisual(bool pinned)
    {
        pinBtn.Background = pinned ? ImmortalUi.PillBg : ImmortalUi.OutlineBg;
        pinBtn.BorderBrush = pinned ? ImmortalUi.GoldBrush : ImmortalUi.SubtleBorder;
    }
}

internal sealed class JournalWindow : Window
{
    readonly TextBlock focusMetric = new() { FontSize = 13.5, Foreground = ImmortalUi.TextPrimary };
    readonly TextBlock taskMetric = new() { FontSize = 13.5, Foreground = ImmortalUi.TextPrimary };
    readonly TextBlock spiritMetric = new() { FontSize = 13.5, Foreground = ImmortalUi.GoldText, FontWeight = FontWeights.SemiBold };
    readonly Grid chartGrid = new() { Height = 128 };
    readonly ProductivityData data;
    readonly Progress progress;

    public JournalWindow(ProductivityData data, Progress progress)
    {
        this.data = data;
        this.progress = progress;
        Width = 400;
        Height = 545;
        MinWidth = 320;
        ImmortalUi.CreateCard(this, "Nhật ký tu luyện", out var body, panelKey: "journal");

        var dock = new DockPanel { Height = 422 };

        // Top hero card: chibi + Today metrics
        var heroCard = new Border
        {
            Background = ImmortalUi.ItemBg,
            BorderBrush = ImmortalUi.SubtleBorder,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(12, 12, 12, 12),
            Margin = new Thickness(0, 2, 0, 14)
        };
        var heroGrid = new Grid();
        heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var chibi = new CharacterRenderer { Width = 88, Height = 100, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
        chibi.Equip(0, 0);
        chibi.Draw(Pose.Idle, 1.0, false, false);
        heroGrid.Children.Add(chibi);

        var metrics = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var todayPill = new Border
        {
            Background = ImmortalUi.OutlineBg,
            BorderBrush = ImmortalUi.GoldBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(12, 3, 12, 3),
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 0, 0, 8),
            Child = new TextBlock { Text = "Hôm nay", Foreground = ImmortalUi.TextPrimary, FontSize = 12.5, FontWeight = FontWeights.SemiBold }
        };
        metrics.Children.Add(todayPill);
        metrics.Children.Add(MetricRow(new TextBlock { Text = "🎯", FontSize = 13.5, Foreground = ImmortalUi.GoldText }, focusMetric));
        metrics.Children.Add(MetricRow(new TextBlock { Text = "☑", FontSize = 13.5, Foreground = ImmortalUi.GoldText }, taskMetric));
        metrics.Children.Add(MetricRow(ImmortalUi.LotusGlyph(15, goldTint: true), spiritMetric));
        Grid.SetColumn(metrics, 1);
        heroGrid.Children.Add(metrics);
        heroCard.Child = heroGrid;
        DockPanel.SetDock(heroCard, Dock.Top);
        dock.Children.Add(heroCard);

        var footer = new StackPanel { Margin = new Thickness(0, 6, 0, 2) };
        footer.Children.Add(ImmortalUi.LotusDivider());
        var histBtn = ImmortalUi.PillButton("🕒  Xem lịch sử", true, (_, _) => OpenHistoryDialog(), 22);
        histBtn.Width = 220;
        histBtn.Height = 44;
        histBtn.FontSize = 14.5;
        histBtn.HorizontalAlignment = HorizontalAlignment.Center;
        histBtn.Margin = new Thickness(0, 6, 0, 0);
        footer.Children.Add(histBtn);
        DockPanel.SetDock(footer, Dock.Bottom);
        dock.Children.Add(footer);

        // 7-day bar chart card
        var chartCard = new Border
        {
            Background = ImmortalUi.ItemBg,
            BorderBrush = ImmortalUi.SubtleBorder,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(12, 14, 12, 12),
            VerticalAlignment = VerticalAlignment.Stretch
        };
        chartGrid.Height = 145;
        chartCard.Child = chartGrid;
        dock.Children.Add(chartCard);
        body.Children.Add(dock);

        Closing += (_, e) => { e.Cancel = true; Hide(); };
        Render();
    }

    static UIElement MetricRow(UIElement icon, TextBlock valueTb)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) };
        if (icon is FrameworkElement fe)
        {
            fe.Margin = new Thickness(0, 0, 7, 0);
            fe.VerticalAlignment = VerticalAlignment.Center;
        }
        sp.Children.Add(icon);
        sp.Children.Add(valueTb);
        return sp;
    }

    public void Render()
    {
        var todayRec = data.GetOrCreateDay(DateTime.Today);
        focusMetric.Text = $"{todayRec.FocusMinutes} phút tập trung";
        taskMetric.Text = $"{todayRec.TasksCompleted} nhiệm vụ";
        spiritMetric.Text = $"+{todayRec.SpiritEarned} linh lực";

        var week = data.GetWeekStats(DateTime.Today);
        int maxMins = Math.Max(1, week.Max(w => w.FocusMinutes));
        string[] labels = ["T2", "T3", "T4", "T5", "T6", "T7", "CN"];

        chartGrid.Children.Clear();
        chartGrid.ColumnDefinitions.Clear();
        for (int i = 0; i < 7; i++)
        {
            chartGrid.ColumnDefinitions.Add(new ColumnDefinition());
            var rec = week[i];
            double h = rec.FocusMinutes == 0 ? 8 : Math.Max(14, 86.0 * rec.FocusMinutes / maxMins);
            var col = new DockPanel { Margin = new Thickness(3, 0, 3, 0) };
            var lbl = new TextBlock
            {
                Text = labels[i],
                Foreground = ImmortalUi.MutedText,
                FontSize = 11.5,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 6, 0, 0)
            };
            DockPanel.SetDock(lbl, Dock.Bottom);
            col.Children.Add(lbl);

            var bar = new Border
            {
                Width = 22,
                Height = h,
                CornerRadius = new CornerRadius(6, 6, 3, 3),
                Background = rec.FocusMinutes == 0 ? ImmortalUi.OutlineBg : ImmortalUi.ChartBarBrush,
                BorderBrush = ImmortalUi.SubtleBorder,
                BorderThickness = new Thickness(0.8),
                VerticalAlignment = VerticalAlignment.Bottom,
                ToolTip = $"{labels[i]} ({rec.DateYmd})\n{rec.FocusMinutes} phút tập trung • {rec.TasksCompleted} nhiệm vụ • +{rec.SpiritEarned} linh lực"
            };
            col.Children.Add(bar);
            Grid.SetColumn(col, i);
            chartGrid.Children.Add(col);
        }
    }

    void OpenHistoryDialog()
    {
        var dlg = new Window
        {
            Owner = this,
            Width = 370,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Topmost = Topmost
        };
        ImmortalUi.CreateCard(dlg, "Lịch sử tu luyện", out var body);

        var stack = new StackPanel();
        var ordered = data.DailyStats
            .Where(d => d.FocusMinutes > 0 || d.TasksCompleted > 0 || d.SpiritEarned > 0)
            .OrderByDescending(d => d.DateYmd)
            .Take(14)
            .ToList();

        if (ordered.Count == 0)
        {
            stack.Children.Add(new TextBlock
            {
                Text = "Chưa có hoạt động nào được ghi nhận.",
                Foreground = ImmortalUi.MutedText,
                FontSize = 13,
                Margin = new Thickness(0, 4, 0, 8)
            });
        }
        else
        {
            foreach (var d in ordered)
            {
                stack.Children.Add(new Border
                {
                    Background = ImmortalUi.ItemBg,
                    BorderBrush = ImmortalUi.SubtleBorder,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(10, 7, 10, 7),
                    Margin = new Thickness(0, 0, 0, 6),
                    Child = new TextBlock
                    {
                        Text = $"{d.DateYmd}  •  {d.FocusMinutes}p tập trung  •  {d.TasksCompleted} việc  •  +{d.SpiritEarned} linh lực",
                        Foreground = ImmortalUi.TextPrimary,
                        FontSize = 12.5
                    }
                });
            }
        }

        if (progress.History.Count > 0)
        {
            stack.Children.Add(new TextBlock { Text = "Đột phá cảnh giới", Foreground = ImmortalUi.GoldText, FontSize = 13, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 6, 0, 4) });
            stack.Children.Add(new TextBlock
            {
                Text = string.Join("\n", progress.History.AsEnumerable().Reverse()),
                Foreground = ImmortalUi.MutedText,
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap
            });
        }

        body.Children.Add(new ScrollViewer { MaxHeight = 280, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = stack });
        body.Children.Add(new TextBlock { Text = $"Tổng linh lực tích lũy: {data.SpiritPoints:N0}", Foreground = ImmortalUi.GoldText, FontSize = 12.5, Margin = new Thickness(0, 8, 0, 10) });
        body.Children.Add(ImmortalUi.PillButton("Đóng", true, (_, _) => dlg.Close()));
        dlg.ShowDialog();
    }
}
#endif
