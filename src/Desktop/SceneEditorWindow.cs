#if NET10_0_OR_GREATER
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace TienLinh;

internal sealed class SceneEditorWindow : Window
{
    enum ToolMode { WalkPolygon, SpotMeditate, SpotSleep, SpotSit, SpotRead, FlightRoute }

    readonly SceneManager sceneManager;
    readonly Action<string> onSceneSaved;
    readonly TextBox nameBox = new() { Width = 200, Text = "Tiên cảnh của tôi" };
    readonly ComboBox toolBox = new() { Width = 175 };
    readonly ComboBox weatherBox = new() { Width = 110, ItemsSource = new[] { "Clear", "Petals", "Mist", "Breeze", "Rain" }, SelectedIndex = 1 };
    readonly Canvas editorCanvas = new() { Width = 480, Height = 270, ClipToBounds = true, Background = new SolidColorBrush(Color.FromRgb(28, 22, 52)) };
    readonly TextBlock statusText = new() { Foreground = ImmortalUi.MutedText, FontSize = 11.5, Margin = new Thickness(0, 4, 0, 6) };

    readonly List<NormalizedPoint> walkPoly = [];
    readonly List<NormalizedPoint> flightPts = [];
    readonly List<SceneSpot> spots = [];
    string? backgroundImagePath;
    ToolMode mode = ToolMode.WalkPolygon;

    static readonly JsonSerializerOptions SaveJsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public SceneEditorWindow(SceneManager sceneManager, Action<string> onSceneSaved)
    {
        this.sceneManager = sceneManager;
        this.onSceneSaved = onSceneSaved;

        Title = "Scene Editor • Thiết kế Tiên Cảnh";
        Width = 540;
        SizeToContent = SizeToContent.Height;
        ImmortalUi.CreateCard(this, "Scene Editor", out var body, "Tạo tiên cảnh từ hình nền cá nhân", panelKey: "scene-editor");

        var topRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        topRow.Children.Add(new TextBlock { Text = "Tên cảnh:", Foreground = ImmortalUi.MutedText, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        topRow.Children.Add(nameBox);
        topRow.Children.Add(new TextBlock { Text = "Thời tiết:", Foreground = ImmortalUi.MutedText, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 6, 0) });
        topRow.Children.Add(weatherBox);
        body.Children.Add(topRow);

        var toolRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        toolBox.ItemsSource = new[]
        {
            "Vẽ vùng đi bộ (Polygon)",
            "Đặt điểm Đả tọa",
            "Đặt điểm Ngủ",
            "Đặt điểm Ngồi",
            "Đặt điểm Đọc sách",
            "Vẽ đường bay"
        };
        toolBox.SelectedIndex = 0;
        toolBox.SelectionChanged += (_, _) => mode = (ToolMode)Math.Clamp(toolBox.SelectedIndex, 0, 5);
        toolRow.Children.Add(toolBox);

        var bgBtn = ImmortalUi.PillButton("Chọn ảnh nền...", false, (_, _) => PickBackground(), 12);
        bgBtn.Margin = new Thickness(8, 0, 6, 0);
        var clearBtn = ImmortalUi.PillButton("Xóa nét", false, (_, _) => { walkPoly.Clear(); flightPts.Clear(); spots.Clear(); Redraw(); }, 12);
        toolRow.Children.Add(bgBtn);
        toolRow.Children.Add(clearBtn);
        body.Children.Add(toolRow);

        var frame = new Border
        {
            BorderBrush = ImmortalUi.GoldBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Child = editorCanvas,
            Margin = new Thickness(0, 0, 0, 6)
        };
        body.Children.Add(frame);

        editorCanvas.MouseLeftButtonDown += OnCanvasClick;
        body.Children.Add(statusText);

        var footer = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        var previewBtn = ImmortalUi.PillButton("Xem trước di chuyển", false, (_, _) => PreviewWalk(), 12);
        var importBtn = ImmortalUi.PillButton("Nhập scene.json", false, (_, _) => ImportScene(), 12);
        var saveBtn = ImmortalUi.PillButton("Lưu & Áp dụng", true, (_, _) => SaveScene(), 12);
        foreach (var b in new[] { previewBtn, importBtn, saveBtn })
        {
            b.Margin = new Thickness(6, 0, 0, 0);
            footer.Children.Add(b);
        }
        body.Children.Add(footer);

        Redraw();
    }

    void PickBackground()
    {
        var dlg = new OpenFileDialog { Filter = "Ảnh nền|*.png;*.jpg;*.jpeg;*.webp" };
        if (dlg.ShowDialog(this) != true) return;
        backgroundImagePath = dlg.FileName;
        Redraw();
        statusText.Text = $"Đã nạp nền: {System.IO.Path.GetFileName(backgroundImagePath)}";
    }

    void OnCanvasClick(object sender, MouseButtonEventArgs e)
    {
        var pt = e.GetPosition(editorCanvas);
        double nx = Math.Clamp(pt.X / editorCanvas.Width, 0, 1);
        double ny = Math.Clamp(pt.Y / editorCanvas.Height, 0, 1);

        switch (mode)
        {
            case ToolMode.WalkPolygon:
                walkPoly.Add(new NormalizedPoint(Math.Round(nx, 3), Math.Round(ny, 3)));
                statusText.Text = $"Đã thêm đỉnh vùng đi bộ ({walkPoly.Count} điểm). Cần >= 3 điểm.";
                break;
            case ToolMode.FlightRoute:
                flightPts.Add(new NormalizedPoint(Math.Round(nx, 3), Math.Round(ny, 3)));
                statusText.Text = $"Đã thêm điểm đường bay ({flightPts.Count} điểm).";
                break;
            default:
                var kind = mode switch
                {
                    ToolMode.SpotMeditate => SceneSpotKind.Meditate,
                    ToolMode.SpotSleep => SceneSpotKind.Sleep,
                    ToolMode.SpotSit => SceneSpotKind.Sit,
                    _ => SceneSpotKind.Read
                };
                spots.RemoveAll(s => s.Kind == kind);
                spots.Add(new SceneSpot { Id = $"custom-{kind.ToString().ToLowerInvariant()}", Name = kind.ToString(), Kind = kind, X = Math.Round(nx, 3), Y = Math.Round(ny, 3) });
                statusText.Text = $"Đã đặt điểm {kind} tại ({nx:0.00}, {ny:0.00}).";
                break;
        }
        Redraw();
    }

    void Redraw(NormalizedPoint? previewMarker = null)
    {
        editorCanvas.Children.Clear();
        if (!string.IsNullOrWhiteSpace(backgroundImagePath) && File.Exists(backgroundImagePath))
        {
            try
            {
                var bmp = new BitmapImage(new Uri(backgroundImagePath));
                editorCanvas.Children.Add(new Image { Source = bmp, Width = editorCanvas.Width, Height = editorCanvas.Height, Stretch = Stretch.UniformToFill, Opacity = 0.85 });
            }
            catch { }
        }

        if (walkPoly.Count >= 2)
        {
            var poly = new Polygon
            {
                Stroke = Brushes.LightGreen,
                StrokeThickness = 1.8,
                Fill = new SolidColorBrush(Color.FromArgb(45, 140, 255, 170)),
                Points = new PointCollection(walkPoly.Select(p => new Point(p.X * editorCanvas.Width, p.Y * editorCanvas.Height)))
            };
            editorCanvas.Children.Add(poly);
        }

        if (flightPts.Count >= 2)
        {
            var line = new Polyline
            {
                Stroke = Brushes.DeepSkyBlue,
                StrokeThickness = 1.8,
                StrokeDashArray = [4, 3],
                Points = new PointCollection(flightPts.Select(p => new Point(p.X * editorCanvas.Width, p.Y * editorCanvas.Height)))
            };
            editorCanvas.Children.Add(line);
        }

        foreach (var s in spots)
        {
            var dot = new Ellipse { Width = 12, Height = 12, Fill = ImmortalUi.GoldBrush, Stroke = Brushes.White, StrokeThickness = 1.2, ToolTip = s.Kind.ToString() };
            Canvas.SetLeft(dot, s.X * editorCanvas.Width - 6);
            Canvas.SetTop(dot, s.Y * editorCanvas.Height - 6);
            editorCanvas.Children.Add(dot);
        }

        if (previewMarker != null)
        {
            var marker = new Ellipse { Width = 14, Height = 14, Fill = Brushes.Plum, Stroke = Brushes.White, StrokeThickness = 2 };
            Canvas.SetLeft(marker, previewMarker.X * editorCanvas.Width - 7);
            Canvas.SetTop(marker, previewMarker.Y * editorCanvas.Height - 7);
            editorCanvas.Children.Add(marker);
        }
    }

    async void PreviewWalk()
    {
        var pts = walkPoly.Count >= 2 ? walkPoly : spots.Select(s => new NormalizedPoint(s.X, s.Y)).ToList();
        if (pts.Count < 2)
        {
            statusText.Text = "Hãy vẽ ít nhất 2 điểm để xem trước.";
            return;
        }
        foreach (var p in pts)
        {
            Redraw(p);
            await Task.Delay(320);
        }
        Redraw();
    }

    void ImportScene()
    {
        var dlg = new OpenFileDialog { Filter = "Scene JSON|scene.json;*.json" };
        if (dlg.ShowDialog(this) != true) return;
        try
        {
            var def = JsonSerializer.Deserialize<SceneDefinition>(File.ReadAllText(dlg.FileName), new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, true) }
            });
            List<string> errs = [];
            if (def == null || !SceneManager.Validate(def, out errs))
            {
                statusText.Text = "Tệp scene.json không hợp lệ: " + string.Join(", ", errs);
                return;
            }
            nameBox.Text = def.Name;
            walkPoly.Clear();
            if (def.WalkablePolygons.Count > 0) walkPoly.AddRange(def.WalkablePolygons[0].Points);
            flightPts.Clear();
            if (def.FlightRoutes.Count > 0) flightPts.AddRange(def.FlightRoutes[0].Points);
            spots.Clear();
            spots.AddRange(def.Spots);
            Redraw();
            statusText.Text = $"Đã nạp tiên cảnh \"{def.Name}\".";
        }
        catch
        {
            statusText.Text = "Không thể đọc tệp scene.json.";
        }
    }

    void SaveScene()
    {
        string rawName = string.IsNullOrWhiteSpace(nameBox.Text) ? "Tiên cảnh tùy chỉnh" : nameBox.Text.Trim();
        string safeId = new string(rawName.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray()).Trim('-');
        if (string.IsNullOrWhiteSpace(safeId)) safeId = "custom-scene";

        var finalPoly = walkPoly.Count >= 3
            ? walkPoly.ToList()
            : [new(0.30, 0.72), new(0.75, 0.72), new(0.75, 0.86), new(0.30, 0.86)];
        var finalSpots = spots.Count > 0
            ? spots.ToList()
            : [new SceneSpot { Id = "custom-meditate", Name = "Điểm tu luyện", Kind = SceneSpotKind.Meditate, X = 0.52, Y = 0.78 }];

        var def = new SceneDefinition
        {
            Id = safeId,
            Name = rawName,
            Description = "Tiên cảnh do người dùng thiết kế bằng Scene Editor.",
            DesignWidth = 1920,
            DesignHeight = 1080,
            UnlockRealmIndex = 0,
            Layers = [new SceneLayerConfig { Id = "bg", Kind = SceneLayerKind.Background, ZIndex = 0 }],
            WalkablePolygons = [new ScenePolygon { Id = "main", Points = finalPoly }],
            FlightRoutes = flightPts.Count >= 2 ? [new ScenePath { Id = "flight", IsFlightRoute = true, Points = flightPts.ToList() }] : [],
            Spots = finalSpots,
            Weather = new SceneWeatherConfig { DefaultWeather = weatherBox.SelectedItem?.ToString() ?? "Petals" }
        };

        if (!SceneManager.Validate(def, out var errors))
        {
            statusText.Text = string.Join("; ", errors);
            return;
        }

        string dir = System.IO.Path.Combine(SceneManager.LocateScenesRoot(), safeId);
        Directory.CreateDirectory(dir);
        if (!string.IsNullOrWhiteSpace(backgroundImagePath) && File.Exists(backgroundImagePath))
        {
            string ext = System.IO.Path.GetExtension(backgroundImagePath);
            File.Copy(backgroundImagePath, System.IO.Path.Combine(dir, "bg" + ext), true);
            File.WriteAllText(System.IO.Path.Combine(dir, "index.html"), $"<!DOCTYPE html><html><body style='margin:0;overflow:hidden;background:#141028'><img src='bg{ext}' style='width:100vw;height:100vh;object-fit:cover'/></body></html>");
        }
        else
        {
            File.WriteAllText(System.IO.Path.Combine(dir, "index.html"), "<!DOCTYPE html><html><body style='margin:0;width:100vw;height:100vh;background:linear-gradient(#1f1740,#463472)'></body></html>");
        }

        File.WriteAllText(System.IO.Path.Combine(dir, "scene.json"), JsonSerializer.Serialize(def, SaveJsonOptions));
        File.WriteAllText(System.IO.Path.Combine(dir, "LivelyInfo.json"), JsonSerializer.Serialize(new
        {
            AppVersion = "2.2.1.0",
            Title = rawName,
            Desc = def.Description,
            Author = "User",
            Type = "web",
            FileName = "index.html"
        }, new JsonSerializerOptions { WriteIndented = true }));

        sceneManager.Reload();
        onSceneSaved(safeId);
        statusText.Text = $"Đã lưu tiên cảnh \"{rawName}\"!";
    }
}
#endif
