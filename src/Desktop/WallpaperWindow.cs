#if NET10_0_OR_GREATER
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace TienLinh;

internal sealed class WallpaperWindow : Window
{
    readonly IWallpaperEngine engine;
    readonly WallpaperSyncBridge bridge;
    readonly SceneManager sceneManager;
    readonly WeatherEngine weatherEngine;
    readonly DayNightEngine dayNightEngine;
    readonly PerformanceManager perfManager;
    readonly Action openSceneEditor;
    readonly int currentRealmIndex;
    readonly WallpaperSettings settings;
    readonly Action saveSettings;
    readonly Func<Task> syncLifecycle;

    readonly ComboBox sceneBox;
    readonly TextBlock sceneDescText;
    readonly CheckBox enableCb;
    readonly CheckBox autoStartCb;
    readonly CheckBox pauseFsCb;
    readonly CheckBox pauseHiddenCb;
    readonly CheckBox restoreCb;
    readonly ComboBox layoutBox;
    readonly ComboBox monitorBox;
    readonly ComboBox weatherBox;
    readonly ComboBox dayNightBox;
    readonly ComboBox perfBox;
    readonly ComboBox fpsBox;
    readonly Slider volumeSlider;
    readonly TextBlock statusText;
    readonly TextBlock sourceText;
    readonly ListBox customList;

    public WallpaperWindow(
        IWallpaperEngine engine,
        WallpaperSyncBridge bridge,
        SceneManager sceneManager,
        WeatherEngine weatherEngine,
        DayNightEngine dayNightEngine,
        PerformanceManager perfManager,
        Action openSceneEditor,
        int currentRealmIndex,
        WallpaperSettings settings,
        Action saveSettings,
        Func<Task> syncLifecycle)
    {
        this.engine = engine;
        this.bridge = bridge;
        this.sceneManager = sceneManager;
        this.weatherEngine = weatherEngine;
        this.dayNightEngine = dayNightEngine;
        this.perfManager = perfManager;
        this.openSceneEditor = openSceneEditor;
        this.currentRealmIndex = currentRealmIndex;
        this.settings = settings;
        this.saveSettings = saveSettings;
        this.syncLifecycle = syncLifecycle;

        Title = "Tiên Cảnh • Hình nền động";
        Width = 490;
        SizeToContent = SizeToContent.Height;

        ImmortalUi.CreateCard(this, "Tiên Cảnh & Hình nền", out var body, "Lively Wallpaper + Sync Bridge", panelKey: "wallpaper");

        statusText = new TextBlock
        {
            Foreground = ImmortalUi.MutedText,
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 10)
        };
        body.Children.Add(statusText);

        var sceneRow = new Grid { Margin = new Thickness(0, 0, 0, 4) };
        sceneRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(130) });
        sceneRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var sceneLabels = sceneManager.Scenes.Select(s =>
            sceneManager.IsUnlocked(s.Definition, currentRealmIndex)
                ? s.Definition.Name
                : $"{s.Definition.Name} (Mở ở {Stage.All[Math.Clamp(s.Definition.UnlockRealmIndex, 0, Stage.All.Length - 1)].Name})").ToList();
        sceneBox = new ComboBox { ItemsSource = sceneLabels, Margin = new Thickness(0, 0, 0, 4) };
        int selSceneIdx = -1;
        for (int i = 0; i < sceneManager.Scenes.Count; i++)
        {
            if (string.Equals(sceneManager.Scenes[i].Definition.Id, settings.ActiveSceneId, StringComparison.OrdinalIgnoreCase))
            {
                selSceneIdx = i;
                break;
            }
        }
        if (selSceneIdx < 0 && sceneManager.Scenes.Count > 0) selSceneIdx = 0;
        sceneBox.SelectedIndex = selSceneIdx;
        AddRow(sceneRow, 0, "Tiên cảnh mẫu:", sceneBox);
        body.Children.Add(sceneRow);

        sceneDescText = new TextBlock
        {
            Foreground = ImmortalUi.MutedText,
            FontSize = 11.5,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 8)
        };
        body.Children.Add(sceneDescText);

        sceneBox.SelectionChanged += (_, _) =>
        {
            int idx = sceneBox.SelectedIndex;
            if (idx < 0 || idx >= sceneManager.Scenes.Count) return;
            var entry = sceneManager.Scenes[idx];
            if (!sceneManager.IsUnlocked(entry.Definition, currentRealmIndex)) return;
            settings.ActiveSceneId = entry.Definition.Id;
            settings.ActiveSourcePath = entry.DirectoryPath;
            saveSettings();
            UpdateLabels();
        };

        enableCb = new CheckBox
        {
            Content = "Bật hình nền động (Lively Wallpaper)",
            IsChecked = settings.Enabled,
            Foreground = ImmortalUi.GoldText,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 6)
        };
        autoStartCb = new CheckBox
        {
            Content = "Tự khởi động hình nền khi mở TienLinhAI",
            IsChecked = settings.AutoStartWithApp,
            Foreground = ImmortalUi.MutedText,
            Margin = new Thickness(0, 0, 0, 6)
        };
        pauseFsCb = new CheckBox
        {
            Content = "Tạm dừng khi chơi game / ứng dụng toàn màn hình",
            IsChecked = settings.PauseOnFullscreen,
            Foreground = ImmortalUi.MutedText,
            Margin = new Thickness(0, 0, 0, 6)
        };
        pauseHiddenCb = new CheckBox
        {
            Content = "Giảm tải khi Desktop bị khóa hoặc tắt màn hình",
            IsChecked = settings.PauseWhenDesktopHidden,
            Foreground = ImmortalUi.MutedText,
            Margin = new Thickness(0, 0, 0, 6)
        };
        restoreCb = new CheckBox
        {
            Content = "Khôi phục hình nền Windows gốc khi tắt",
            IsChecked = settings.RestoreOriginalOnDisable,
            Foreground = ImmortalUi.MutedText,
            Margin = new Thickness(0, 0, 0, 10)
        };

        body.Children.Add(enableCb);
        body.Children.Add(autoStartCb);
        body.Children.Add(pauseFsCb);
        body.Children.Add(pauseHiddenCb);
        body.Children.Add(restoreCb);

        var grid = new Grid { Margin = new Thickness(0, 0, 0, 10) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(130) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        layoutBox = new ComboBox { ItemsSource = new[] { "Theo từng màn hình", "Trải rộng (Span)", "Nhân bản (Duplicate)" }, SelectedIndex = (int)settings.Layout, Margin = new Thickness(0, 0, 0, 6) };
        var displays = engine.GetDisplays();
        var monItems = new List<string> { "Tất cả / Màn hình chính" };
        monItems.AddRange(displays.Select(d => $"Màn hình {d.Index} ({d.Width}x{d.Height}){(d.IsPrimary ? " • Chính" : "")}"));
        monitorBox = new ComboBox { ItemsSource = monItems, SelectedIndex = settings.TargetMonitorIndex > 0 && settings.TargetMonitorIndex <= displays.Count ? settings.TargetMonitorIndex : 0, Margin = new Thickness(0, 0, 0, 6) };
        weatherBox = new ComboBox { ItemsSource = new[] { "Quang đãng", "Gió nhẹ", "Sương mù", "Hoa rơi", "Mưa phùn", "Lôi kiếp" }, SelectedIndex = (int)weatherEngine.Current, Margin = new Thickness(0, 0, 0, 6) };
        dayNightBox = new ComboBox { ItemsSource = new[] { "Theo giờ hệ thống", "Buổi sáng", "Buổi trưa", "Hoàng hôn", "Ban đêm" }, SelectedIndex = Math.Clamp((int)dayNightEngine.Mode, 0, 4), Margin = new Thickness(0, 0, 0, 6) };
        perfBox = new ComboBox { ItemsSource = new[] { "Tiết kiệm", "Cân bằng", "Chất lượng cao", "Trình diễn", "Tự động" }, SelectedIndex = Math.Clamp((int)settings.Performance, 0, 4), Margin = new Thickness(0, 0, 0, 6) };
        fpsBox = new ComboBox { ItemsSource = new[] { 15, 30, 60 }, SelectedItem = settings.FpsCap is 15 or 30 or 60 ? settings.FpsCap : 30, Margin = new Thickness(0, 0, 0, 6) };
        volumeSlider = new Slider { Minimum = 0, Maximum = 100, Value = settings.Volume, VerticalAlignment = VerticalAlignment.Center };

        AddRow(grid, 0, "Bố cục đa màn:", layoutBox);
        AddRow(grid, 1, "Màn hình:", monitorBox);
        AddRow(grid, 2, "Thời tiết:", weatherBox);
        AddRow(grid, 3, "Ngày / Đêm:", dayNightBox);
        AddRow(grid, 4, "Hiệu năng:", perfBox);
        AddRow(grid, 5, "Giới hạn FPS:", fpsBox);
        AddRow(grid, 6, "Âm lượng:", volumeSlider);
        body.Children.Add(grid);

        weatherBox.SelectionChanged += (_, _) => weatherEngine.SetWeather((WeatherKind)Math.Clamp(weatherBox.SelectedIndex, 0, 5), 1.0, Environment.TickCount64);
        dayNightBox.SelectionChanged += (_, _) => dayNightEngine.SetMode((DayNightMode)Math.Clamp(dayNightBox.SelectedIndex, 0, 4), 10.0, Environment.TickCount64);
        perfBox.SelectionChanged += (_, _) =>
        {
            settings.Performance = (PerformanceProfile)Math.Clamp(perfBox.SelectedIndex, 0, 4);
            perfManager.Profile = settings.Performance;
            saveSettings();
        };
        fpsBox.SelectionChanged += (_, _) =>
        {
            if (fpsBox.SelectedItem is int f)
            {
                settings.FpsCap = f;
                perfManager.PreferredFpsCap = f;
                saveSettings();
            }
        };

        sourceText = new TextBlock
        {
            Foreground = ImmortalUi.MutedText,
            FontSize = 11.5,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(0, 0, 0, 6)
        };
        body.Children.Add(sourceText);

        customList = new ListBox
        {
            Height = 96,
            Background = new SolidColorBrush(Color.FromArgb(40, 20, 14, 38)),
            Foreground = Brushes.White,
            BorderBrush = ImmortalUi.ItemBorder,
            Margin = new Thickness(0, 0, 0, 10)
        };
        foreach (string item in settings.CustomWallpapers)
            customList.Items.Add(item);
        if (!string.IsNullOrWhiteSpace(settings.ActiveSourcePath))
            customList.SelectedItem = settings.ActiveSourcePath;
        customList.SelectionChanged += (_, _) =>
        {
            if (customList.SelectedItem is string p)
            {
                settings.ActiveSourcePath = p;
                saveSettings();
                UpdateLabels();
            }
        };
        body.Children.Add(customList);

        var actions = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        var importBtn = ImmortalUi.PillButton("Nhập MP4/WebM/GIF/HTML...", false, async (_, _) => await ImportWallpaperAsync(), 12);
        var applyBtn = ImmortalUi.PillButton("Áp dụng", true, async (_, _) => await ApplySelectedAsync(), 12);
        var pauseBtn = ImmortalUi.PillButton("Tạm dừng / Tiếp tục", false, async (_, _) => await TogglePauseAsync(), 12);
        var restoreBtn = ImmortalUi.PillButton("Khôi phục nền gốc", false, async (_, _) => await RestoreAsync(), 12);
        var editorBtn = ImmortalUi.PillButton("Scene Editor...", false, (_, _) => openSceneEditor(), 12);
        foreach (var b in new[] { importBtn, applyBtn, pauseBtn, restoreBtn, editorBtn })
        {
            b.Margin = new Thickness(0, 0, 8, 6);
            actions.Children.Add(b);
        }
        body.Children.Add(actions);

        enableCb.Click += async (_, _) => await SaveAndSyncAsync();
        autoStartCb.Click += (_, _) => SaveOnly();
        pauseFsCb.Click += (_, _) => SaveOnly();
        pauseHiddenCb.Click += (_, _) => SaveOnly();
        restoreCb.Click += (_, _) => SaveOnly();
        layoutBox.SelectionChanged += async (_, _) => await SaveAndSyncAsync();
        monitorBox.SelectionChanged += async (_, _) => await SaveAndSyncAsync();
        volumeSlider.ValueChanged += async (_, _) =>
        {
            settings.Volume = (int)Math.Round(volumeSlider.Value);
            saveSettings();
            await engine.SetVolumeAsync(settings.Volume);
        };

        UpdateLabels();
    }

    static void AddRow(Grid grid, int row, string label, UIElement control)
    {
        var lbl = new TextBlock
        {
            Text = label,
            Foreground = ImmortalUi.MutedText,
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 6)
        };
        Grid.SetRow(lbl, row);
        Grid.SetColumn(lbl, 0);
        Grid.SetRow(control, row);
        Grid.SetColumn(control, 1);
        grid.Children.Add(lbl);
        grid.Children.Add(control);
    }

    void SaveOnly()
    {
        settings.Enabled = enableCb.IsChecked == true;
        settings.AutoStartWithApp = autoStartCb.IsChecked == true;
        settings.PauseOnFullscreen = pauseFsCb.IsChecked == true;
        settings.PauseWhenDesktopHidden = pauseHiddenCb.IsChecked == true;
        settings.RestoreOriginalOnDisable = restoreCb.IsChecked == true;
        settings.Layout = (WallpaperLayoutMode)Math.Clamp(layoutBox.SelectedIndex, 0, 2);
        settings.TargetMonitorIndex = monitorBox.SelectedIndex <= 0 ? -1 : monitorBox.SelectedIndex;
        saveSettings();
        UpdateLabels();
    }

    async Task SaveAndSyncAsync()
    {
        SaveOnly();
        await syncLifecycle();
        UpdateLabels();
    }

    async Task ImportWallpaperAsync()
    {
        var dlg = new OpenFileDialog
        {
            Title = "Chọn hình nền động cá nhân",
            Filter = "Hình nền hỗ trợ|*.mp4;*.webm;*.gif;*.html;*.htm;*.png;*.jpg;*.jpeg|Tất cả tệp|*.*"
        };
        if (dlg.ShowDialog(this) != true) return;

        string libDir = Path.Combine(Program.Folder, "CustomWallpapers");
        string? imported = await engine.ImportCustomWallpaperAsync(dlg.FileName, libDir);
        if (imported == null) return;

        if (!settings.CustomWallpapers.Contains(imported, StringComparer.OrdinalIgnoreCase))
        {
            settings.CustomWallpapers.Add(imported);
            customList.Items.Add(imported);
        }
        settings.ActiveSourcePath = imported;
        settings.Enabled = true;
        enableCb.IsChecked = true;
        customList.SelectedItem = imported;
        saveSettings();
        await syncLifecycle();
        UpdateLabels();
    }

    async Task ApplySelectedAsync()
    {
        if (string.IsNullOrWhiteSpace(settings.ActiveSourcePath))
        {
            await ImportWallpaperAsync();
            return;
        }
        settings.Enabled = true;
        enableCb.IsChecked = true;
        saveSettings();
        await syncLifecycle();
        UpdateLabels();
    }

    async Task TogglePauseAsync()
    {
        if (engine.IsPaused) await engine.ResumeAsync();
        else await engine.PauseAsync();
        UpdateLabels();
    }

    async Task RestoreAsync()
    {
        settings.Enabled = false;
        enableCb.IsChecked = false;
        saveSettings();
        await engine.RestoreOriginalAsync();
        UpdateLabels();
    }

    public void UpdateLabels()
    {
        string engineStatus = !engine.IsAvailable
            ? engine.UnavailableReason ?? "Không tìm thấy Lively Wallpaper"
            : engine.IsRunning
                ? (engine.IsPaused ? "Lively đang tạm dừng" : "Lively đang hoạt động")
                : "Lively sẵn sàng (chưa chạy)";
        string bridgeStatus = bridge.IsListening
            ? $"SyncBridge: 127.0.0.1:{bridge.Port} ({bridge.ConnectedClientCount} kết nối)"
            : "SyncBridge: Chưa bật";
        statusText.Text = $"{engineStatus}  •  {bridgeStatus}";
        if (sceneBox.SelectedIndex >= 0 && sceneBox.SelectedIndex < sceneManager.Scenes.Count)
        {
            var entry = sceneManager.Scenes[sceneBox.SelectedIndex];
            bool unlocked = sceneManager.IsUnlocked(entry.Definition, currentRealmIndex);
            sceneDescText.Text = unlocked
                ? entry.Definition.Description
                : $"[Chưa mở khóa] {entry.Definition.Description}";
        }
        else
        {
            sceneDescText.Text = "Chưa tìm thấy tiên cảnh trong assets/scenes.";
        }
        sourceText.Text = string.IsNullOrWhiteSpace(settings.ActiveSourcePath)
            ? "Nguồn hiện tại: Mặc định (Thanh Vân Tiên Đảo)"
            : $"Nguồn hiện tại: {settings.ActiveSourcePath}";
    }
}
#endif
