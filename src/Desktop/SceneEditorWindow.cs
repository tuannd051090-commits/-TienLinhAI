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
    enum ToolMode { WalkPolygon, FlightRoute, SpotMeditate, SpotSleep, SpotSit, SpotRead }

    readonly SceneManager sceneManager;
    readonly Action<string> onSceneSaved;
    readonly TextBox nameBox = new() { Width = 190, Text = "Tiên cảnh của tôi" };
    readonly ComboBox weatherBox = new() { Width = 110, ItemsSource = new[] { "Clear", "Petals", "Mist", "Breeze", "Rain" }, SelectedIndex = 1 };
    readonly Grid stageHost = new() { Width = 520, Height = 292, ClipToBounds = true, Background = new SolidColorBrush(Color.FromRgb(26, 20, 48)) };
    readonly Image bgImage = new() { Stretch = Stretch.UniformToFill, IsHitTestVisible = false };
    readonly MediaElement bgVideo = new() { LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Close, Stretch = Stretch.UniformToFill, Volume = 0, IsHitTestVisible = false };
    readonly Canvas editorCanvas = new() { Width = 520, Height = 292, Background = Brushes.Transparent };
    readonly CharacterRenderer previewPet = new() { Width = 64, Height = 75, IsHitTestVisible = false, Visibility = Visibility.Collapsed };
    readonly TextBlock statusText = new() { Foreground = ImmortalUi.MutedText, FontSize = 11.5, Margin = new Thickness(0, 4, 0, 6) };

    readonly List<NormalizedPoint> walkPoly = [];
    readonly List<NormalizedPoint> flightPts = [];
    readonly List<SceneSpot> spots = [];
    string? backgroundMediaPath;
    bool isVideoBg;
    bool previewing;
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
        Width = 580;
        SizeToContent = SizeToContent.Height;
        ImmortalUi.CreateCard(this, "Scene Editor", out var body, "1. Chọn Ảnh/Video nền → 2. Vẽ vùng đi bộ/bay → 3. Xem trước & Lưu", panelKey: "scene-editor");

        var topRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        topRow.Children.Add(new TextBlock { Text = "Tên cảnh:", Foreground = ImmortalUi.MutedText, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        topRow.Children.Add(nameBox);
        topRow.Children.Add(new TextBlock { Text = "Thời tiết:", Foreground = ImmortalUi.MutedText, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 6, 0) });
        topRow.Children.Add(weatherBox);
        var bgBtn = ImmortalUi.PillButton("Chọn Ảnh / Video nền...", false, (_, _) => PickBackground(), 11.5);
        bgBtn.Margin = new Thickness(10, 0, 0, 0);
        topRow.Children.Add(bgBtn);
        body.Children.Add(topRow);

        var toolRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        void AddTool(string label, ToolMode m)
        {
            var btn = ImmortalUi.PillButton(label, m == mode, (_, _) =>
            {
                mode = m;
                statusText.Text = $"Đang chọn công cụ: {label}. Nhấp lên khung ảnh bên dưới để đặt điểm.";
            }, 11);
            btn.Margin = new Thickness(0, 0, 5, 4);
            toolRow.Children.Add(btn);
        }
        AddTool("Vùng đi bộ (Xanh lá)", ToolMode.WalkPolygon);
        AddTool("Đường bay (Xanh dương)", ToolMode.FlightRoute);
        AddTool("Đả tọa", ToolMode.SpotMeditate);
        AddTool("Ngủ", ToolMode.SpotSleep);
        AddTool("Ngồi", ToolMode.SpotSit);
        AddTool("Đọc sách", ToolMode.SpotRead);
        var clearBtn = ImmortalUi.PillButton("Xóa nét", false, (_, _) => { walkPoly.Clear(); flightPts.Clear(); spots.Clear(); Redraw(); }, 11);
        clearBtn.Margin = new Thickness(0, 0, 0, 4);
        toolRow.Children.Add(clearBtn);
        body.Children.Add(toolRow);

        bgVideo.MediaEnded += (_, _) => { bgVideo.Position = TimeSpan.Zero; bgVideo.Play(); };
        stageHost.Children.Add(bgImage);
        stageHost.Children.Add(bgVideo);
        stageHost.Children.Add(editorCanvas);
        stageHost.Children.Add(previewPet);

        var frame = new Border
        {
            BorderBrush = ImmortalUi.GoldBrush,
            BorderThickness = new Thickness(1.2),
            CornerRadius = new CornerRadius(10),
            Child = stageHost,
            ClipToBounds = true,
            Margin = new Thickness(0, 0, 0, 6)
        };
        body.Children.Add(frame);

        editorCanvas.MouseLeftButtonDown += OnCanvasClick;
        body.Children.Add(statusText);

        var footer = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        var previewBtn = ImmortalUi.PillButton("▶ Xem trước Thanh Y di chuyển", false, async (_, _) => await PreviewWalkAsync(), 12);
        var importBtn = ImmortalUi.PillButton("Nhập scene.json", false, (_, _) => ImportScene(), 12);
        var saveBtn = ImmortalUi.PillButton("Lưu & Áp dụng ngay", true, (_, _) => SaveScene(), 12);
        foreach (var b in new[] { previewBtn, importBtn, saveBtn })
        {
            b.Margin = new Thickness(6, 0, 0, 0);
            footer.Children.Add(b);
        }
        body.Children.Add(footer);

        Closed += (_, _) => { previewing = false; try { bgVideo.Stop(); bgVideo.Close(); } catch { } };
        Redraw();
    }

    void PickBackground()
    {
        var dlg = new OpenFileDialog { Filter = "Ảnh hoặc Video nền|*.png;*.jpg;*.jpeg;*.webp;*.mp4;*.webm;*.gif" };
        if (dlg.ShowDialog(this) != true) return;
        backgroundMediaPath = dlg.FileName;
        var kind = WallpaperMediaDetector.Detect(backgroundMediaPath);
        isVideoBg = kind is WallpaperMediaKind.Mp4 or WallpaperMediaKind.WebM;

        if (isVideoBg)
        {
            bgImage.Source = null;
            bgVideo.Source = new Uri(backgroundMediaPath);
            bgVideo.Visibility = Visibility.Visible;
            bgVideo.Play();
        }
        else
        {
            try { bgVideo.Stop(); bgVideo.Source = null; } catch { }
            bgVideo.Visibility = Visibility.Collapsed;
            try { bgImage.Source = new BitmapImage(new Uri(backgroundMediaPath)); } catch { }
        }
        statusText.Text = $"Đã nạp nền: {System.IO.Path.GetFileName(backgroundMediaPath)}";
    }

    void OnCanvasClick(object sender, MouseButtonEventArgs e)
    {
        var pt = e.GetPosition(editorCanvas);
        double nx = Math.Round(Math.Clamp(pt.X / editorCanvas.Width, 0, 1), 3);
        double ny = Math.Round(Math.Clamp(pt.Y / editorCanvas.Height, 0, 1), 3);

        switch (mode)
        {
            case ToolMode.WalkPolygon:
                walkPoly.Add(new NormalizedPoint(nx, ny));
                statusText.Text = $"Đã thêm đỉnh vùng đi bộ ({walkPoly.Count} điểm).";
                break;
            case ToolMode.FlightRoute:
                flightPts.Add(new NormalizedPoint(nx, ny));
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
                spots.Add(new SceneSpot { Id = $"custom-{kind.ToString().ToLowerInvariant()}", Name = kind.ToString(), Kind = kind, X = nx, Y = ny });
                statusText.Text = $"Đã đặt điểm {kind} tại ({nx:0.00}, {ny:0.00}).";
                break;
        }
        Redraw();
    }

    void Redraw()
    {
        editorCanvas.Children.Clear();
        if (walkPoly.Count >= 2)
        {
            var poly = new Polygon
            {
                Stroke = Brushes.LightGreen,
                StrokeThickness = 2,
                Fill = new SolidColorBrush(Color.FromArgb(48, 120, 255, 160)),
                Points = new PointCollection(walkPoly.Select(p => new Point(p.X * editorCanvas.Width, p.Y * editorCanvas.Height)))
            };
            editorCanvas.Children.Add(poly);
        }

        if (flightPts.Count >= 2)
        {
            var line = new Polyline
            {
                Stroke = Brushes.DeepSkyBlue,
                StrokeThickness = 2,
                StrokeDashArray = [5, 3],
                Points = new PointCollection(flightPts.Select(p => new Point(p.X * editorCanvas.Width, p.Y * editorCanvas.Height)))
            };
            editorCanvas.Children.Add(line);
        }

        foreach (var s in spots)
        {
            var dot = new Ellipse { Width = 12, Height = 12, Fill = ImmortalUi.GoldBrush, Stroke = Brushes.White, StrokeThickness = 1.4, ToolTip = s.Kind.ToString() };
            Canvas.SetLeft(dot, s.X * editorCanvas.Width - 6);
            Canvas.SetTop(dot, s.Y * editorCanvas.Height - 6);
            editorCanvas.Children.Add(dot);
        }
    }

    async Task PreviewWalkAsync()
    {
        if (previewing) { previewing = false; previewPet.Visibility = Visibility.Collapsed; return; }
        var route = new List<(NormalizedPoint Pt, Pose Pose)>();
        foreach (var p in walkPoly) route.Add((p, Pose.Walk));
        foreach (var p in flightPts) route.Add((p, Pose.Fly));
        foreach (var s in spots) route.Add((new(s.X, s.Y), s.Kind == SceneSpotKind.Meditate ? Pose.Meditation : s.Kind == SceneSpotKind.Sleep ? Pose.Sleep : Pose.Sit));

        if (route.Count < 2)
        {
            statusText.Text = "Hãy vẽ ít nhất 2 điểm (vùng đi bộ hoặc đường bay) để xem trước Thanh Y.";
            return;
        }

        previewing = true;
        previewPet.Visibility = Visibility.Visible;
        previewPet.HorizontalAlignment = HorizontalAlignment.Left;
        previewPet.VerticalAlignment = VerticalAlignment.Top;
        statusText.Text = "Đang xem trước Tiểu Thanh Y di chuyển theo đường đã vẽ...";

        for (int i = 0; i < route.Count && previewing; i++)
        {
            var a = route[i];
            var b = route[(i + 1) % route.Count];
            bool flip = b.Pt.X < a.Pt.X;
            int steps = 16;
            for (int s = 0; s <= steps && previewing; s++)
            {
                double u = s / (double)steps;
                double nx = a.Pt.X + (b.Pt.X - a.Pt.X) * u;
                double ny = a.Pt.Y + (b.Pt.Y - a.Pt.Y) * u;
                previewPet.Margin = new Thickness(nx * editorCanvas.Width - 32, ny * editorCanvas.Height - 64, 0, 0);
                previewPet.Draw(a.Pose, Environment.TickCount64 / 1000d, flip, false);
                await Task.Delay(35);
            }
        }
        previewing = false;
        previewPet.Visibility = Visibility.Collapsed;
        statusText.Text = "Hoàn tất xem trước.";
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
        catch { statusText.Text = "Không thể đọc tệp scene.json."; }
    }

    void SaveScene()
    {
        string rawName = string.IsNullOrWhiteSpace(nameBox.Text) ? "Tiên cảnh tùy chỉnh" : nameBox.Text.Trim();
        string safeId = new string(rawName.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray()).Trim('-');
        if (string.IsNullOrWhiteSpace(safeId)) safeId = "custom-scene";

        var finalPoly = walkPoly.Count >= 3
            ? walkPoly.ToList()
            : [new(0.28, 0.72), new(0.76, 0.72), new(0.76, 0.87), new(0.28, 0.87)];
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
        string mediaTag = "<div style='position:fixed;inset:0;background:linear-gradient(#1f1740,#463472)'></div>";
        if (!string.IsNullOrWhiteSpace(backgroundMediaPath) && File.Exists(backgroundMediaPath))
        {
            string ext = System.IO.Path.GetExtension(backgroundMediaPath);
            File.Copy(backgroundMediaPath, System.IO.Path.Combine(dir, "bg" + ext), true);
            var kind = WallpaperMediaDetector.Detect(backgroundMediaPath);
            mediaTag = kind is WallpaperMediaKind.Mp4 or WallpaperMediaKind.WebM
                ? $"<video src='bg{ext}' autoplay loop muted playsinline style='position:fixed;inset:0;width:100vw;height:100vh;object-fit:cover'></video>"
                : $"<img src='bg{ext}' style='position:fixed;inset:0;width:100vw;height:100vh;object-fit:cover'/>";
        }

        File.WriteAllText(System.IO.Path.Combine(dir, "sync-config.js"), "window.TIENLINH_SYNC = window.TIENLINH_SYNC || { ws: '', token: '' };\n");
        File.WriteAllText(System.IO.Path.Combine(dir, "index.html"),
            $"<!DOCTYPE html><html><body style='margin:0;overflow:hidden;background:#141028'>{mediaTag}<canvas id='fx' style='position:fixed;inset:0;width:100vw;height:100vh;pointer-events:none'></canvas><script src='sync-config.js'></script><script>const c=document.getElementById('fx'),x=c.getContext('2d');let w=c.width=innerWidth,h=c.height=innerHeight;onresize=()=>{{w=c.width=innerWidth;h=c.height=innerHeight}};let paused=false;const cfg=window.TIENLINH_SYNC||{{}};if(cfg.ws&&cfg.token){{const ws=new WebSocket(cfg.ws+'?token='+encodeURIComponent(cfg.token));ws.onmessage=e=>{{try{{paused=!!JSON.parse(e.data).Paused}}catch{{}}}};}}const pts=Array.from({{length:28}},()=>({{x:Math.random(),y:Math.random(),vx:-0.01-Math.random()*0.01,vy:0.015+Math.random()*0.015,r:2+Math.random()*3}}));let lt=performance.now();function loop(ts){{const dt=Math.min(0.05,(ts-lt)/1000);lt=ts;if(!paused&&!document.hidden){{x.clearRect(0,0,w,h);for(const p of pts){{p.x+=p.vx*dt;p.y+=p.vy*dt;if(p.y>1.05||p.x<-0.05){{p.x=0.1+Math.random()*0.95;p.y=-0.03;}}x.fillStyle='rgba(255,206,226,0.72)';x.beginPath();x.ellipse(p.x*w,p.y*h,p.r,p.r*0.55,ts*0.001,0,Math.PI*2);x.fill();}}}}requestAnimationFrame(loop);}}requestAnimationFrame(loop);</script></body></html>");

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
        statusText.Text = $"Đã lưu & áp dụng \"{rawName}\"!";
    }
}
#endif
