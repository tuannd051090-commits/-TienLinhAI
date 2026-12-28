#if NET10_0_OR_GREATER
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace TienLinh;

internal sealed class ComboStudioWindow : Window
{
    readonly ProductivityData data;
    readonly Action save;
    readonly ComboBox seqBox = new() { Width = 200 };
    readonly TextBox nameBox = new() { Width = 190 };
    readonly TextBox scheduleBox = new() { Width = 72 };
    readonly ComboBox triggerBox = new() { Width = 155 };
    readonly CheckBox enabledBox = new() { Content = "Bật tự động", Foreground = ImmortalUi.MutedText, VerticalAlignment = VerticalAlignment.Center };
    readonly ComboBox actionPicker = new() { Width = 210 };
    readonly StackPanel timelinePanel = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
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
        triggerBox.ItemsSource = new[] { "Thủ công", "Theo giờ (HH:mm)", "Mỗi giờ", "Định kỳ (phút)", "Khi rảnh", "Khi xong việc", "Khi đột phá", "Ngẫu nhiên" };
        triggerBox.Margin = new Thickness(8, 0, 6, 0);
        metaRow.Children.Add(triggerBox);
        scheduleBox.ToolTip = "Nhập HH:mm nếu chọn Theo giờ";
        metaRow.Children.Add(scheduleBox);
        enabledBox.Margin = new Thickness(8, 4, 0, 0);
        metaRow.Children.Add(enabledBox);
        body.Children.Add(metaRow);

        body.Children.Add(new TextBlock { Text = "Timeline chuỗi chiêu:", Foreground = ImmortalUi.GoldText, FontSize = 11.5, Margin = new Thickness(0, 0, 0, 4) });
        body.Children.Add(timelinePanel);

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
        var exportBtn = ImmortalUi.PillButton("Xuất JSON", false, (_, _) =>
        {
            if (current == null) return;
            CommitMeta();
            var dlg = new SaveFileDialog { Filter = "Combo JSON|*.json", FileName = $"{current.Name}.combo.json" };
            if (dlg.ShowDialog(this) != true) return;
            File.WriteAllText(dlg.FileName, ComboStudioIntegration.ExportJson(current));
            statusText.Text = "Đã xuất cấu hình combo.";
        }, 12);
        exportBtn.Margin = new Thickness(0, 0, 8, 0);
        var importBtn = ImmortalUi.PillButton("Nhập JSON", false, (_, _) =>
        {
            var dlg = new OpenFileDialog { Filter = "Combo JSON|*.json" };
            if (dlg.ShowDialog(this) != true) return;
            string raw = File.ReadAllText(dlg.FileName);
            if (!ComboStudioIntegration.TryImportJson(raw, out var imported, out var err) || imported == null)
            {
                statusText.Text = err ?? "Không thể nhập combo.";
                return;
            }
            data.Combos.Add(imported);
            save();
            RefreshSeqList(imported);
            statusText.Text = $"Đã nhập \"{imported.Name}\" an toàn.";
        }, 12);
        importBtn.Margin = new Thickness(0, 0, 8, 0);
        footer.Children.Add(importBtn);
        footer.Children.Add(exportBtn);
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
        triggerBox.SelectedIndex = Math.Clamp((int)seq.TriggerMode, 0, 7);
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
        current.TriggerMode = (ComboTriggerMode)Math.Clamp(triggerBox.SelectedIndex, 0, 7);
        current.Enabled = enabledBox.IsChecked == true;
        for (int i = 0; i < current.Steps.Count; i++)
            current.Steps[i] = ActionRegistry.Normalize(current.Steps[i]);
    }

    void RenderSteps()
    {
        stepsPanel.Children.Clear();
        timelinePanel.Children.Clear();
        if (current == null) return;
        var slots = ComboStudioIntegration.ComputeTimelineSlots(current);
        long totalMs = Math.Max(1, slots.LastOrDefault()?.EndMs ?? 1);
        foreach (var slot in slots)
        {
            double frac = (double)(slot.EndMs - slot.StartMs) / totalMs;
            double barW = Math.Max(46, Math.Round(460 * frac));
            var block = new Border
            {
                Width = barW,
                Height = 22,
                Margin = new Thickness(0, 0, 3, 0),
                CornerRadius = new CornerRadius(5),
                Background = new SolidColorBrush(Color.FromArgb(140, 152, 112, 232)),
                BorderBrush = ImmortalUi.GoldBrush,
                BorderThickness = new Thickness(0.8),
                ToolTip = $"{slot.DisplayName}: {slot.StartMs}ms → {slot.EndMs}ms ({slot.EnvironmentEffect})",
                Child = new TextBlock
                {
                    Text = slot.DisplayName,
                    FontSize = 10,
                    Foreground = Brushes.White,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(4, 0, 4, 0),
                    TextTrimming = TextTrimming.CharacterEllipsis
                }
            };
            timelinePanel.Children.Add(block);
        }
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

            var envBox = new ComboBox
            {
                ItemsSource = new[] { "None", "Petals", "Thunder", "Lotus", "Mist", "QiStorm" },
                SelectedItem = step.EnvironmentEffect,
                Width = 76,
                Margin = new Thickness(2, 0, 6, 0),
                ToolTip = "Hiệu ứng môi trường"
            };
            if (envBox.SelectedItem == null) envBox.SelectedIndex = 0;
            envBox.SelectionChanged += (_, _) => { if (envBox.SelectedItem is string ef) step.EnvironmentEffect = ef; };
            row.Children.Add(envBox);

            var sndBox = new ComboBox
            {
                ItemsSource = new[] { "None", "sword_qi", "ten_thousand_swords", "lotus_shield", "heavenly_thunder", "ice_wind", "fireball", "barrier", "teleport", "spirit_beast", "spirit_heal" },
                SelectedItem = step.SoundEffect,
                Width = 92,
                Margin = new Thickness(0, 0, 6, 0),
                ToolTip = "Âm thanh chiêu thức"
            };
            if (sndBox.SelectedItem == null) sndBox.SelectedIndex = 0;
            sndBox.SelectionChanged += (_, _) => { if (sndBox.SelectedItem is string sf) step.SoundEffect = sf; };
            row.Children.Add(sndBox);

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
