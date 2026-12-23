#if NET10_0_OR_GREATER
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace TienLinh;

internal sealed class ComboStudioWindow : Window
{
    readonly ProductivityData data;
    readonly Action save;
    readonly ComboBox seqBox = new() { Width = 210 };
    readonly TextBox nameBox = new() { Width = 210 };
    readonly TextBox scheduleBox = new() { Width = 92 };
    readonly CheckBox enabledBox = new() { Content = "Tự động theo lịch", Foreground = ImmortalUi.MutedText, VerticalAlignment = VerticalAlignment.Center };
    readonly ComboBox actionPicker = new() { Width = 210 };
    readonly StackPanel stepsPanel = new();
    readonly TextBlock statusText = new() { Foreground = ImmortalUi.MutedText, FontSize = 11.5 };
    ComboSequence? current;

    public event Action<ComboSequence>? PlayComboRequested;

    public ComboStudioWindow(ProductivityData data, Action save)
    {
        this.data = data;
        this.save = save;
        Title = "Combo Studio • Chuỗi hành động";
        Width = 540;
        SizeToContent = SizeToContent.Height;
        ImmortalUi.CreateCard(this, "Combo Studio", out var body, "Tạo chuỗi hành động & hiệu ứng", panelKey: "combo");

        EnsureDefaultCombo();

        var topRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        seqBox.DisplayMemberPath = "Name";
        seqBox.SelectionChanged += (_, _) =>
        {
            if (seqBox.SelectedItem is ComboSequence seq) LoadSequence(seq);
        };
        topRow.Children.Add(seqBox);

        var newBtn = ImmortalUi.PillButton("+ Chuỗi mới", false, (_, _) =>
        {
            var seq = new ComboSequence
            {
                Name = $"Chuỗi {data.Combos.Count + 1}",
                Steps = [ActionRegistry.CreateDefaultStep("CastHandSeal"), ActionRegistry.CreateDefaultStep("SummonSword")]
            };
            data.Combos.Add(seq);
            save();
            RefreshSeqList(seq);
        }, 12);
        newBtn.Margin = new Thickness(8, 0, 0, 0);
        topRow.Children.Add(newBtn);

        var delBtn = ImmortalUi.PillButton("Xóa", false, (_, _) =>
        {
            if (current == null || data.Combos.Count <= 1) return;
            data.Combos.Remove(current);
            save();
            RefreshSeqList(data.Combos.FirstOrDefault());
        }, 12);
        delBtn.Margin = new Thickness(6, 0, 0, 0);
        topRow.Children.Add(delBtn);
        body.Children.Add(topRow);

        var metaRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        metaRow.Children.Add(new TextBlock { Text = "Tên:", Foreground = ImmortalUi.MutedText, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        metaRow.Children.Add(nameBox);
        metaRow.Children.Add(new TextBlock { Text = "Giờ tự động (HH:mm):", Foreground = ImmortalUi.MutedText, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 6, 0) });
        scheduleBox.ToolTip = "Để trống nếu chỉ chạy thủ công, hoặc nhập ví dụ 09:30";
        metaRow.Children.Add(scheduleBox);
        enabledBox.Margin = new Thickness(10, 4, 0, 0);
        metaRow.Children.Add(enabledBox);
        body.Children.Add(metaRow);

        var addRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        actionPicker.ItemsSource = ActionRegistry.All;
        actionPicker.DisplayMemberPath = "DisplayName";
        actionPicker.SelectedIndex = 3; // CastHandSeal
        addRow.Children.Add(actionPicker);
        var addStepBtn = ImmortalUi.PillButton("+ Thêm bước", false, (_, _) =>
        {
            if (current == null || actionPicker.SelectedItem is not ActionDefinition def) return;
            current.Steps.Add(ActionRegistry.CreateDefaultStep(def.Id));
            RenderSteps();
        }, 12);
        addStepBtn.Margin = new Thickness(8, 0, 0, 0);
        addRow.Children.Add(addStepBtn);
        body.Children.Add(addRow);

        var scroll = new ScrollViewer
        {
            MaxHeight = 290,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = stepsPanel,
            Margin = new Thickness(0, 0, 0, 8)
        };
        body.Children.Add(scroll);
        body.Children.Add(statusText);

        var footer = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
        var playBtn = ImmortalUi.PillButton("▶ Chạy thử", true, (_, _) =>
        {
            if (current == null) return;
            CommitMeta();
            save();
            PlayComboRequested?.Invoke(current);
            statusText.Text = $"Đang phát \"{current.Name}\" ({current.Steps.Count} bước)...";
        }, 13);
        var saveBtn = ImmortalUi.PillButton("Lưu chuỗi", false, (_, _) =>
        {
            if (current == null) return;
            CommitMeta();
            save();
            RefreshSeqList(current);
            statusText.Text = $"Đã lưu lúc {DateTime.Now:HH:mm:ss}";
        }, 13);
        saveBtn.Margin = new Thickness(8, 0, 0, 0);
        footer.Children.Add(playBtn);
        footer.Children.Add(saveBtn);
        body.Children.Add(footer);

        Closing += (_, e) => { e.Cancel = true; Hide(); };
        RefreshSeqList(data.Combos.FirstOrDefault());
    }

    void EnsureDefaultCombo()
    {
        if (data.Combos.Count > 0) return;
        data.Combos.Add(new ComboSequence
        {
            Name = "Triệu hồi linh kiếm",
            Steps =
            [
                ActionRegistry.CreateDefaultStep("CastHandSeal"),
                ActionRegistry.CreateDefaultStep("SummonSword")
            ]
        });
    }

    public void Render()
    {
        EnsureDefaultCombo();
        RefreshSeqList(current ?? data.Combos.FirstOrDefault());
    }

    void RefreshSeqList(ComboSequence? select)
    {
        seqBox.ItemsSource = null;
        seqBox.ItemsSource = data.Combos;
        seqBox.SelectedItem = select ?? data.Combos.FirstOrDefault();
        if (seqBox.SelectedItem is ComboSequence seq) LoadSequence(seq);
    }

    void LoadSequence(ComboSequence seq)
    {
        current = seq;
        nameBox.Text = seq.Name;
        scheduleBox.Text = seq.AutoScheduleHHmm;
        enabledBox.IsChecked = seq.Enabled;
        RenderSteps();
    }

    void CommitMeta()
    {
        if (current == null) return;
        var n = nameBox.Text.Trim();
        if (!string.IsNullOrEmpty(n)) current.Name = n;
        var hhmm = scheduleBox.Text.Trim();
        current.AutoScheduleHHmm = TimeSpan.TryParse(hhmm, out var ts) ? $"{ts.Hours:D2}:{ts.Minutes:D2}" : "";
        current.Enabled = enabledBox.IsChecked == true;
        for (int i = 0; i < current.Steps.Count; i++)
            current.Steps[i] = ActionRegistry.Normalize(current.Steps[i]);
    }

    void RenderSteps()
    {
        stepsPanel.Children.Clear();
        if (current == null) return;
        for (int i = 0; i < current.Steps.Count; i++)
        {
            int idx = i;
            var step = current.Steps[i];
            var def = ActionRegistry.Find(step.ActionId);
            var card = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(36, 255, 255, 255)),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(10, 8, 10, 8),
                Margin = new Thickness(0, 0, 0, 6)
            };
            var row = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            row.Children.Add(new TextBlock
            {
                Text = $"{i + 1}. {def?.DisplayName ?? step.ActionId}",
                Foreground = ImmortalUi.GoldText,
                FontWeight = FontWeights.SemiBold,
                Width = 148,
                VerticalAlignment = VerticalAlignment.Center
            });

            var durBox = new TextBox { Text = step.DurationMs.ToString(), Width = 54, Margin = new Thickness(4, 0, 4, 0) };
            durBox.TextChanged += (_, _) => { if (int.TryParse(durBox.Text, out int ms)) step.DurationMs = ms; };
            row.Children.Add(new TextBlock { Text = "ms:", Foreground = ImmortalUi.MutedText, VerticalAlignment = VerticalAlignment.Center });
            row.Children.Add(durBox);

            var spdBox = new ComboBox { ItemsSource = new[] { 0.5, 0.75, 1.0, 1.25, 1.5, 2.0 }, SelectedItem = step.Speed, Width = 58, Margin = new Thickness(4, 0, 4, 0) };
            if (spdBox.SelectedItem == null) spdBox.SelectedIndex = 2;
            spdBox.SelectionChanged += (_, _) => { if (spdBox.SelectedItem is double s) step.Speed = s; };
            row.Children.Add(new TextBlock { Text = "×", Foreground = ImmortalUi.MutedText, VerticalAlignment = VerticalAlignment.Center });
            row.Children.Add(spdBox);

            var rngBox = new TextBox { Text = step.RangeH.ToString("0.0"), Width = 40, Margin = new Thickness(4, 0, 4, 0) };
            rngBox.TextChanged += (_, _) => { if (double.TryParse(rngBox.Text, out double r)) step.RangeH = r; };
            row.Children.Add(new TextBlock { Text = "Phạm vi:", Foreground = ImmortalUi.MutedText, VerticalAlignment = VerticalAlignment.Center });
            row.Children.Add(rngBox);

            var vfxCb = new CheckBox { Content = "VFX", IsChecked = step.VfxEnabled, Foreground = ImmortalUi.MutedText, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 6, 0) };
            vfxCb.Click += (_, _) => step.VfxEnabled = vfxCb.IsChecked == true;
            row.Children.Add(vfxCb);

            var rm = ImmortalUi.PillButton("✕", false, (_, _) =>
            {
                current.Steps.RemoveAt(idx);
                RenderSteps();
            }, 11);
            rm.Padding = new Thickness(7, 2, 7, 2);
            row.Children.Add(rm);

            card.Child = row;
            stepsPanel.Children.Add(card);
        }
    }
}
#endif
