#if NET10_0_OR_GREATER
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Microsoft.Win32;

namespace TienLinh;

internal sealed class WallpaperWindow : Window
{
    sealed record LibraryItem(string Label, string SourcePath, string? SceneId, string Description, bool Unlocked);

    readonly IWallpaperEngine engine;
    readonly WallpaperSyncBridge bridge;
    readonly SceneManager sceneManager;
    readonly WeatherEngine weatherEngine;
    readonly DayNightEngine dayNightEngine;
    readonly PerformanceManager perfManager;
    readonly Action openSceneEditor;
    readonly Action<bool> setPetVisible;
    readonly int currentRealmIndex;
    readonly WallpaperSettings settings;
    readonly Action saveSettings;
    readonly Func<Task> syncLifecycle;

    readonly ListBox libraryList = new();
    readonly List<LibraryItem> libraryItems = [];
    readonly WebView2 previewWeb = new();
    readonly TextBlock previewFallbackText = new();
    readonly TextBlock sceneDescText = new();
    readonly TextBlock statusText = new();

    readonly CheckBox enableCb;
    readonly CheckBox autoStartCb;
    readonly CheckBox pauseFsCb;
    readonly CheckBox restoreCb;
    readonly ComboBox layoutBox;
    readonly ComboBox monitorBox;
    readonly ComboBox weatherBox;
    readonly ComboBox dayNightBox;
    readonly ComboBox perfBox;
    readonly ComboBox fpsBox;
    readonly Slider volumeSlider;

    bool webReady;
    string? pendingPreviewPath;

    public WallpaperWindow(
        IWallpaperEngine engine,
        WallpaperSyncBridge bridge,
        SceneManager sceneManager,
        WeatherEngine weatherEngine,
        DayNightEngine dayNightEngine,
        PerformanceManager perfManager,
        Action openSceneEditor,
        Action<bool> setPetVisible,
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
        this.setPetVisible = setPetVisible;
        this.currentRealmIndex = currentRealmIndex;
        this.settings = settings;
        this.saveSettings = saveSettings;
        this.syncLifecycle = syncLifecycle;

        Title = "Tiên Cảnh • Hình nền tương tác";
        Width = 760;
        SizeToContent = SizeToContent.Height;

        ImmortalUi.CreateCard(this, "Tiên Cảnh & Hình nền", out var body, "Xem trước trực tiếp & điều khiển thế giới tu tiên", panelKey: "wallpaper");

        statusText.Foreground = ImmortalUi.MutedText;
        statusText.FontSize = 11.5;
        statusText.Margin = new Thickness(0, 0, 0, 8);
        body.Children.Add(statusText);

        var mainGrid = new Grid();
        mainGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(330) });
        mainGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
        mainGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        // === CỘT TRÁI: XEM TRƯỚC & THƯ VIỆN ===
        var leftCol = new StackPanel();

        var previewFrame = new Border
        {
            Width = 330,
            Height = 186,
            CornerRadius = new CornerRadius(10),
            BorderBrush = ImmortalUi.GoldBrush,
            BorderThickness = new Thickness(1.2),
            Background = new SolidColorBrush(Color.FromRgb(22, 16, 44)),
            ClipToBounds = true,
            Margin = new Thickness(0, 0, 0, 6)
        };
        var previewHost = new Grid();
        previewFallbackText.Foreground = ImmortalUi.MutedText;
        previewFallbackText.FontSize = 12;
        previewFallbackText.HorizontalAlignment = HorizontalAlignment.Center;
        previewFallbackText.VerticalAlignment = VerticalAlignment.Center;
        previewFallbackText.Text = "Đang tải bản xem trước...";
        previewHost.Children.Add(previewFallbackText);
        previewHost.Children.Add(previewWeb);
        previewFrame.Child = previewHost;
        leftCol.Children.Add(previewFrame);

        sceneDescText.Foreground = ImmortalUi.MutedText;
        sceneDescText.FontSize = 11.5;
        sceneDescText.TextWrapping = TextWrapping.Wrap;
        sceneDescText.Margin = new Thickness(0, 0, 0, 8);
        leftCol.Children.Add(sceneDescText);

        leftCol.Children.Add(new TextBlock
        {
            Text = "Thư viện Tiên Cảnh & Hình nền cá nhân:",
            Foreground = ImmortalUi.GoldText,
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 4)
        });

        libraryList.Height = 138;
        libraryList.Background = new SolidColorBrush(Color.FromArgb(45, 20, 14, 38));
        libraryList.Foreground = Brushes.White;
        libraryList.BorderBrush = ImmortalUi.ItemBorder;
        libraryList.Margin = new Thickness(0, 0, 0, 6);
        libraryList.SelectionChanged += (_, _) => OnLibrarySelectionChanged();
        leftCol.Children.Add(libraryList);

        var libBtns = new WrapPanel();
        var importBtn = ImmortalUi.PillButton("+ Nhập Video/Ảnh", false, async (_, _) => await ImportWallpaperAsync(), 11.5);
        var removeBtn = ImmortalUi.PillButton("✕ Xóa mục chọn", false, (_, _) => RemoveSelectedCustom(), 11.5);
        importBtn.Margin = new Thickness(0, 0, 6, 0);
        libBtns.Children.Add(importBtn);
        libBtns.Children.Add(removeBtn);
        leftCol.Children.Add(libBtns);

        Grid.SetColumn(leftCol, 0);
        mainGrid.Children.Add(leftCol);

        // === CỘT PHẢI: CHẾ ĐỘ NHANH & CÀI ĐẶT ===
        var rightCol = new StackPanel();

        rightCol.Children.Add(new TextBlock
        {
            Text = "Chế độ nhanh:",
            Foreground = ImmortalUi.GoldText,
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 4)
        });

        var presetWrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        void AddPreset(string title, Action run)
        {
            var btn = ImmortalUi.PillButton(title, false, (_, _) => run(), 11);
            btn.Margin = new Thickness(0, 0, 5, 5);
            presetWrap.Children.Add(btn);
        }
        AddPreset("Nhân vật + Tiên cảnh", async () => { setPetVisible(true); settings.Enabled = true; enableCb!.IsChecked = true; await SaveAndSyncAsync(); });
        AddPreset("Chỉ nhân vật", async () => { setPetVisible(true); settings.Enabled = false; enableCb!.IsChecked = false; await SaveAndSyncAsync(); });
        AddPreset("Chỉ hình nền", async () => { setPetVisible(false); settings.Enabled = true; enableCb!.IsChecked = true; await SaveAndSyncAsync(); });
        AddPreset("Tập trung", async () =>
        {
            perfBox!.SelectedIndex = 0; fpsBox!.SelectedItem = 15;
            var focusScene = sceneManager.Find("truc-lam-tinh-vien");
            if (focusScene != null && sceneManager.IsUnlocked(focusScene.Definition, currentRealmIndex))
            {
                settings.ActiveSceneId = focusScene.Definition.Id;
                settings.ActiveSourcePath = focusScene.DirectoryPath;
            }
            settings.Enabled = true; enableCb!.IsChecked = true;
            await SaveAndSyncAsync();
            RebuildLibrary();
        });
        AddPreset("Tiết kiệm", () => { perfBox!.SelectedIndex = 0; fpsBox!.SelectedItem = 15; });
        AddPreset("Trình diễn", () => { perfBox!.SelectedIndex = 3; fpsBox!.SelectedItem = 60; });
        rightCol.Children.Add(presetWrap);

        enableCb = new CheckBox { Content = "Bật hình nền động", IsChecked = settings.Enabled, Foreground = ImmortalUi.GoldText, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) };
        autoStartCb = new CheckBox { Content = "Tự khởi động cùng TienLinhAI", IsChecked = settings.AutoStartWithApp, Foreground = ImmortalUi.MutedText, Margin = new Thickness(0, 0, 0, 4) };
        pauseFsCb = new CheckBox { Content = "Tạm dừng khi chơi game / toàn màn hình", IsChecked = settings.PauseOnFullscreen, Foreground = ImmortalUi.MutedText, Margin = new Thickness(0, 0, 0, 4) };
        restoreCb = new CheckBox { Content = "Khôi phục nền Windows gốc khi tắt", IsChecked = settings.RestoreOriginalOnDisable, Foreground = ImmortalUi.MutedText, Margin = new Thickness(0, 0, 0, 8) };

        rightCol.Children.Add(enableCb);
        rightCol.Children.Add(autoStartCb);
        rightCol.Children.Add(pauseFsCb);
        rightCol.Children.Add(restoreCb);

        var grid = new Grid { Margin = new Thickness(0, 0, 0, 10) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(108) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        for (int r = 0; r < 7; r++) grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        layoutBox = new ComboBox { ItemsSource = new[] { "Theo từng màn", "Trải rộng (Span)", "Nhân bản" }, SelectedIndex = (int)settings.Layout, Margin = new Thickness(0, 0, 0, 5) };
        var displays = engine.GetDisplays();
        var monItems = new List<string> { "Tất cả / Màn chính" };
        monItems.AddRange(displays.Select(d => $"Màn {d.Index} ({d.Width}x{d.Height})"));
        monitorBox = new ComboBox { ItemsSource = monItems, SelectedIndex = settings.TargetMonitorIndex > 0 && settings.TargetMonitorIndex <= displays.Count ? settings.TargetMonitorIndex : 0, Margin = new Thickness(0, 0, 0, 5) };
        weatherBox = new ComboBox { ItemsSource = new[] { "Quang đãng", "Gió nhẹ", "Sương mù", "Hoa rơi", "Mưa phùn", "Lôi kiếp" }, SelectedIndex = (int)weatherEngine.Current, Margin = new Thickness(0, 0, 0, 5) };
        dayNightBox = new ComboBox { ItemsSource = new[] { "Theo giờ máy", "Buổi sáng", "Buổi trưa", "Hoàng hôn", "Ban đêm" }, SelectedIndex = Math.Clamp((int)dayNightEngine.Mode, 0, 4), Margin = new Thickness(0, 0, 0, 5) };
        perfBox = new ComboBox { ItemsSource = new[] { "Tiết kiệm", "Cân bằng", "Chất lượng cao", "Trình diễn", "Tự động" }, SelectedIndex = Math.Clamp((int)settings.Performance, 0, 4), Margin = new Thickness(0, 0, 0, 5) };
        fpsBox = new ComboBox { ItemsSource = new[] { 15, 30, 60 }, SelectedItem = settings.FpsCap is 15 or 30 or 60 ? settings.FpsCap : 30, Margin = new Thickness(0, 0, 0, 5) };
        volumeSlider = new Slider { Minimum = 0, Maximum = 100, Value = settings.Volume, VerticalAlignment = VerticalAlignment.Center };

        AddRow(grid, 0, "Thời tiết:", weatherBox);
        AddRow(grid, 1, "Ngày / Đêm:", dayNightBox);
        AddRow(grid, 2, "Màn hình:", monitorBox);
        AddRow(grid, 3, "Bố cục:", layoutBox);
        AddRow(grid, 4, "Hiệu năng:", perfBox);
        AddRow(grid, 5, "Giới hạn FPS:", fpsBox);
        AddRow(grid, 6, "Âm lượng:", volumeSlider);
        rightCol.Children.Add(grid);

        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        var applyBtn = ImmortalUi.PillButton("▶ Áp dụng ngay", true, async (_, _) => await ApplySelectedAsync(), 12);
        var pauseBtn = ImmortalUi.PillButton("Tạm dừng / Tiếp", false, async (_, _) => await TogglePauseAsync(), 11.5);
        var restoreBtn = ImmortalUi.PillButton("Nền gốc", false, async (_, _) => await RestoreAsync(), 11.5);
        var editorBtn = ImmortalUi.PillButton("Scene Editor...", false, (_, _) => openSceneEditor(), 11.5);
        foreach (var b in new[] { editorBtn, restoreBtn, pauseBtn, applyBtn })
        {
            b.Margin = new Thickness(6, 0, 0, 4);
            actions.Children.Add(b);
        }
        rightCol.Children.Add(actions);

        Grid.SetColumn(rightCol, 2);
        mainGrid.Children.Add(rightCol);
        body.Children.Add(mainGrid);

        enableCb.Click += async (_, _) => await SaveAndSyncAsync();
        autoStartCb.Click += (_, _) => SaveOnly();
        pauseFsCb.Click += (_, _) => SaveOnly();
        restoreCb.Click += (_, _) => SaveOnly();
        layoutBox.SelectionChanged += async (_, _) => await SaveAndSyncAsync();
        monitorBox.SelectionChanged += async (_, _) => await SaveAndSyncAsync();
        weatherBox.SelectionChanged += (_, _) => weatherEngine.SetWeather((WeatherKind)Math.Clamp(weatherBox.SelectedIndex, 0, 5), 1.0, Environment.TickCount64);
        dayNightBox.SelectionChanged += (_, _) => dayNightEngine.SetMode((DayNightMode)Math.Clamp(dayNightBox.SelectedIndex, 0, 4), 10.0, Environment.TickCount64);
        perfBox.SelectionChanged += (_, _) => { settings.Performance = (PerformanceProfile)Math.Clamp(perfBox.SelectedIndex, 0, 4); perfManager.Profile = settings.Performance; saveSettings(); };
        fpsBox.SelectionChanged += (_, _) => { if (fpsBox.SelectedItem is int f) { settings.FpsCap = f; perfManager.PreferredFpsCap = f; saveSettings(); } };
        volumeSlider.ValueChanged += async (_, _) => { settings.Volume = (int)Math.Round(volumeSlider.Value); saveSettings(); await engine.SetVolumeAsync(settings.Volume); };

        Closed += (_, _) => { try { previewWeb.Dispose(); } catch { } };
        Loaded += async (_, _) => await InitPreviewAsync();

        RebuildLibrary();
        UpdateLabels();
    }

    async Task InitPreviewAsync()
    {
        try
        {
            string userDataDir = Path.Combine(Program.Folder, "WebView2Preview");
            Directory.CreateDirectory(userDataDir);
            var env = await CoreWebView2Environment.CreateAsync(null, userDataDir);
            await previewWeb.EnsureCoreWebView2Async(env);
            previewWeb.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
            previewWeb.CoreWebView2.Settings.AreDevToolsEnabled = false;
            previewWeb.CoreWebView2.IsMuted = true;
            webReady = true;
            if (!string.IsNullOrWhiteSpace(pendingPreviewPath))
                NavigatePreview(pendingPreviewPath);
        }
        catch
        {
            previewFallbackText.Text = "Không khởi tạo được trình xem trước WebView2.";
        }
    }

    void NavigatePreview(string sourcePath)
    {
        pendingPreviewPath = sourcePath;
        if (!webReady) return;
        try
        {
            string? uri = null;
            if (Directory.Exists(sourcePath))
            {
                string html = Path.Combine(sourcePath, "index.html");
                if (File.Exists(html)) uri = new Uri(Path.GetFullPath(html)).AbsoluteUri;
            }
            else if (File.Exists(sourcePath))
            {
                var kind = WallpaperMediaDetector.Detect(sourcePath);
                if (kind == WallpaperMediaKind.HtmlCanvas)
                {
                    uri = new Uri(Path.GetFullPath(sourcePath)).AbsoluteUri;
                }
                else
                {
                    string mediaUri = new Uri(Path.GetFullPath(sourcePath)).AbsoluteUri;
                    string tag = kind is WallpaperMediaKind.Mp4 or WallpaperMediaKind.WebM
                        ? $"<video src=\"{mediaUri}\" autoplay loop muted playsinline style=\"width:100vw;height:100vh;object-fit:cover\"></video>"
                        : $"<img src=\"{mediaUri}\" style=\"width:100vw;height:100vh;object-fit:cover\"/>";
                    string tmp = Path.Combine(Program.Folder, "WallpaperStaging", "preview-host.html");
                    Directory.CreateDirectory(Path.GetDirectoryName(tmp)!);
                    File.WriteAllText(tmp, $"<!DOCTYPE html><html><body style=\"margin:0;overflow:hidden;background:#000\">{tag}</body></html>");
                    uri = new Uri(tmp).AbsoluteUri;
                }
            }
            if (uri != null) previewWeb.Source = new Uri(uri);
        }
        catch { }
    }

    public void RebuildLibrary()
    {
        sceneManager.Reload();
        libraryItems.Clear();
        libraryList.Items.Clear();

        if (SceneManager.LocateDefaultWallpaperMp4() is string defaultMp4)
        {
            const string label = "🎬 Thanh Vân Tiên Đảo (Ảnh động MP4)";
            libraryItems.Add(new LibraryItem(label, defaultMp4, "thanh-van-tien-dao", "Hình nền động mặc định: Thanh Vân Tiên Đảo (MP4).", true));
            libraryList.Items.Add(label);
        }

        foreach (var s in sceneManager.Scenes)
        {
            bool unlocked = sceneManager.IsUnlocked(s.Definition, currentRealmIndex);
            string label = unlocked
                ? $"✦ {s.Definition.Name}"
                : $"🔒 {s.Definition.Name} (Mở ở {Stage.All[Math.Clamp(s.Definition.UnlockRealmIndex, 0, Stage.All.Length - 1)].Name})";
            libraryItems.Add(new LibraryItem(label, s.DirectoryPath, s.Definition.Id, s.Definition.Description, unlocked));
            libraryList.Items.Add(label);
        }

        foreach (string custom in settings.CustomWallpapers.Where(p => File.Exists(p) || Directory.Exists(p)))
        {
            string name = Path.GetFileName(custom.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            string label = $"🎬 {name}";
            libraryItems.Add(new LibraryItem(label, custom, null, $"Hình nền cá nhân: {name}", true));
            libraryList.Items.Add(label);
        }

        int sel = libraryItems.FindIndex(x =>
            (!string.IsNullOrWhiteSpace(settings.ActiveSourcePath) && string.Equals(x.SourcePath, settings.ActiveSourcePath, StringComparison.OrdinalIgnoreCase)) ||
            (!string.IsNullOrWhiteSpace(settings.ActiveSceneId) && string.Equals(x.SceneId, settings.ActiveSceneId, StringComparison.OrdinalIgnoreCase)));
        if (sel < 0 && libraryItems.Count > 0) sel = 0;
        if (sel >= 0) libraryList.SelectedIndex = sel;
    }

    void OnLibrarySelectionChanged()
    {
        int idx = libraryList.SelectedIndex;
        if (idx < 0 || idx >= libraryItems.Count) return;
        var item = libraryItems[idx];
        sceneDescText.Text = item.Description;
        NavigatePreview(item.SourcePath);

        if (!item.Unlocked) return;
        settings.ActiveSourcePath = item.SourcePath;
        if (!string.IsNullOrWhiteSpace(item.SceneId))
            settings.ActiveSceneId = item.SceneId;
        saveSettings();
        UpdateLabels();
    }

    void RemoveSelectedCustom()
    {
        int idx = libraryList.SelectedIndex;
        if (idx < 0 || idx >= libraryItems.Count) return;
        var item = libraryItems[idx];
        if (item.SceneId != null) return; // Built-in scene
        settings.CustomWallpapers.RemoveAll(p => string.Equals(p, item.SourcePath, StringComparison.OrdinalIgnoreCase));
        if (string.Equals(settings.ActiveSourcePath, item.SourcePath, StringComparison.OrdinalIgnoreCase))
            settings.ActiveSourcePath = "";
        saveSettings();
        RebuildLibrary();
    }

    static void AddRow(Grid grid, int row, string label, UIElement control)
    {
        var lbl = new TextBlock { Text = label, Foreground = ImmortalUi.MutedText, FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 5) };
        Grid.SetRow(lbl, row); Grid.SetColumn(lbl, 0);
        Grid.SetRow(control, row); Grid.SetColumn(control, 1);
        grid.Children.Add(lbl);
        grid.Children.Add(control);
    }

    void SaveOnly()
    {
        settings.Enabled = enableCb.IsChecked == true;
        settings.AutoStartWithApp = autoStartCb.IsChecked == true;
        settings.PauseOnFullscreen = pauseFsCb.IsChecked == true;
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
            settings.CustomWallpapers.Add(imported);
        settings.ActiveSourcePath = imported;
        settings.Enabled = true;
        enableCb.IsChecked = true;
        saveSettings();
        RebuildLibrary();
        await syncLifecycle();
        UpdateLabels();
    }

    async Task ApplySelectedAsync()
    {
        int idx = libraryList.SelectedIndex;
        if (idx >= 0 && idx < libraryItems.Count && !libraryItems[idx].Unlocked)
        {
            MessageBox.Show("Tiên cảnh này chưa mở khóa. Hãy chọn tiên cảnh đã mở hoặc đột phá cảnh giới!", "Tiên Cảnh");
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
            ? engine.UnavailableReason ?? "Chưa sẵn sàng"
            : engine.IsRunning
                ? (engine.IsPaused ? $"{engine.EngineName}: Đang tạm dừng" : $"{engine.EngineName}: Đang chạy")
                : $"{engine.EngineName}: Sẵn sàng";
        string bridgeStatus = bridge.IsListening
            ? $"Đồng bộ: {bridge.ConnectedClientCount} kết nối"
            : "Đồng bộ: Tắt";
        statusText.Text = $"{engineStatus}  •  {bridgeStatus}";
    }
}
#endif
