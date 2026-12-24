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
    enum ZoneTool { WalkRun, Fly, Meditate, Sit }

    readonly SceneManager sceneManager;
    readonly Action<string> onSceneSaved;
    readonly TextBox nameBox = new() { Width = 200, Text = "Tiên cảnh của tôi" };
    readonly Grid stageHost = new() { Width = 540, Height = 304, ClipToBounds = true, Background = new SolidColorBrush(Color.FromRgb(26, 20, 48)) };
    readonly Image bgImage = new() { Stretch = Stretch.UniformToFill, IsHitTestVisible = false };
    readonly MediaElement bgVideo = new() { LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Close, Stretch = Stretch.UniformToFill, Volume = 0, IsHitTestVisible = false };
    readonly Canvas editorCanvas = new() { Width = 540, Height = 304, Background = Brushes.Transparent };
    readonly CharacterRenderer previewPet = new() { Width = 64, Height = 75, IsHitTestVisible = false, Visibility = Visibility.Collapsed };
    readonly TextBlock statusText = new() { Foreground = ImmortalUi.MutedText, FontSize = 11.5, Margin = new Thickness(0, 4, 0, 6) };
    readonly Dictionary<ZoneTool, Button> toolButtons = new();

    readonly List<NormalizedPoint> walkPoly = [];
    readonly List<NormalizedPoint> flyPts = [];
    NormalizedPoint? meditatePt;
    NormalizedPoint? sitPt;

    string? backgroundMediaPath;
    bool previewing;
    ZoneTool mode = ZoneTool.WalkRun;

    static readonly JsonSerializerOptions SaveJsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public SceneEditorWindow(SceneManager sceneManager, Action<string> onSceneSaved)
    {
        this.sceneManager = sceneManager;
        this.onSceneSaved = onSceneSaved;

        Title = "Scene Editor • Phân chia khu vực";
        Width = 600;
        SizeToContent = SizeToContent.Height;
        ImmortalUi.CreateCard(this, "Scene Editor", out var body, "Chọn nền → Phân chia khu vực Đi bộ/Chạy nhảy, Bay, Tọa, Ngồi", panelKey: "scene-editor");

        var topRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        topRow.Children.Add(new TextBlock { Text = "Tên cảnh:", Foreground = ImmortalUi.MutedText, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
        topRow.Children.Add(nameBox);
        var bgBtn = ImmortalUi.PillButton("Chọn Ảnh / Video nền...", false, (_, _) => PickBackground(), 12);
        bgBtn.Margin = new Thickness(10, 0, 0, 0);
        topRow.Children.Add(bgBtn);
        body.Children.Add(topRow);

        var toolRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        void AddTool(string label, ZoneTool t)
        {
            var btn = ImmortalUi.PillButton(label, t == mode, (_, _) => SelectTool(t), 12);
            btn.Margin = new Thickness(0, 0, 6, 4);
            toolButtons[t] = btn;
            toolRow.Children.Add(btn);
        }
        AddTool("1. Đi bộ / Chạy nhảy", ZoneTool.WalkRun);
        AddTool("2. Bay", ZoneTool.Fly);
        AddTool("3. Tọa", ZoneTool.Meditate);
        AddTool("4. Ngồi", ZoneTool.Sit);

        var undoBtn = ImmortalUi.PillButton("Hoàn tác", false, (_, _) => UndoLast(), 12);
        undoBtn.Margin = new Thickness(4, 0, 6, 4);
        var clearBtn = ImmortalUi.PillButton("Xóa hết", false, (_, _) => ClearAll(), 12);
        clearBtn.Margin = new Thickness(0, 0, 0, 4);
        toolRow.Children.Add(undoBtn);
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
        var previewBtn = ImmortalUi.PillButton("▶ Xem trước Thanh Y", false, async (_, _) => await PreviewAsync(), 12);
        var saveBtn = ImmortalUi.PillButton("Lưu & Áp dụng ngay", true, (_, _) => SaveScene(), 12);
        previewBtn.Margin = new Thickness(0, 0, 8, 0);
        footer.Children.Add(previewBtn);
        footer.Children.Add(saveBtn);
        body.Children.Add(footer);

        Closed += (_, _) => { previewing = false; try { bgVideo.Stop(); bgVideo.Close(); } catch { } };
        SelectTool(ZoneTool.WalkRun);
        Redraw();
    }

    void SelectTool(ZoneTool t)
    {
        mode = t;
        foreach (var kv in toolButtons)
            kv.Value.BorderBrush = kv.Key == t ? ImmortalUi.GoldBrush : ImmortalUi.ItemBorder;

        statusText.Text = t switch
        {
            ZoneTool.WalkRun => "Nhấp liên tiếp lên nền để khoanh vùng Đi bộ / Chạy nhảy (tối thiểu 3 điểm).",
            ZoneTool.Fly => "Nhấp liên tiếp lên bầu trời/núi để vẽ đường Bay ngự kiếm (tối thiểu 2 điểm).",
            ZoneTool.Meditate => "Nhấp 1 điểm trên nền để đặt vị trí Đả tọa.",
            ZoneTool.Sit => "Nhấp 1 điểm trên nền để đặt vị trí Ngồi nghỉ.",
            _ => ""
        };
    }

    void UndoLast()
    {
        switch (mode)
        {
            case ZoneTool.WalkRun when walkPoly.Count > 0: walkPoly.RemoveAt(walkPoly.Count - 1); break;
            case ZoneTool.Fly when flyPts.Count > 0: flyPts.RemoveAt(flyPts.Count - 1); break;
            case ZoneTool.Meditate: meditatePt = null; break;
            case ZoneTool.Sit: sitPt = null; break;
        }
        Redraw();
    }

    void ClearAll()
    {
        walkPoly.Clear();
        flyPts.Clear();
        meditatePt = null;
        sitPt = null;
        Redraw();
        statusText.Text = "Đã xóa toàn bộ vùng đã vẽ.";
    }

    void PickBackground()
    {
        var dlg = new OpenFileDialog { Filter = "Ảnh hoặc Video nền|*.png;*.jpg;*.jpeg;*.webp;*.mp4;*.webm;*.gif" };
        if (dlg.ShowDialog(this) != true) return;
        backgroundMediaPath = dlg.FileName;
        var kind = WallpaperMediaDetector.Detect(backgroundMediaPath);
        bool isVideo = kind is WallpaperMediaKind.Mp4 or WallpaperMediaKind.WebM;

        if (isVideo)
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
            case ZoneTool.WalkRun:
                walkPoly.Add(new NormalizedPoint(nx, ny));
                statusText.Text = $"Vùng Đi bộ / Chạy nhảy: {walkPoly.Count} điểm.";
                break;
            case ZoneTool.Fly:
                flyPts.Add(new NormalizedPoint(nx, ny));
                statusText.Text = $"Đường Bay: {flyPts.Count} điểm.";
                break;
            case ZoneTool.Meditate:
                meditatePt = new NormalizedPoint(nx, ny);
                statusText.Text = $"Đã đặt điểm Tọa tại ({nx:0.00}, {ny:0.00}).";
                break;
            case ZoneTool.Sit:
                sitPt = new NormalizedPoint(nx, ny);
                statusText.Text = $"Đã đặt điểm Ngồi tại ({nx:0.00}, {ny:0.00}).";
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
                Fill = new SolidColorBrush(Color.FromArgb(55, 110, 255, 150)),
                Points = new PointCollection(walkPoly.Select(p => new Point(p.X * editorCanvas.Width, p.Y * editorCanvas.Height)))
            };
            editorCanvas.Children.Add(poly);
        }
        foreach (var p in walkPoly) DrawPin(p, Brushes.LightGreen, null);

        if (flyPts.Count >= 2)
        {
            var line = new Polyline
            {
                Stroke = Brushes.DeepSkyBlue,
                StrokeThickness = 2.2,
                StrokeDashArray = [5, 3],
                Points = new PointCollection(flyPts.Select(p => new Point(p.X * editorCanvas.Width, p.Y * editorCanvas.Height)))
            };
            editorCanvas.Children.Add(line);
        }
        foreach (var p in flyPts) DrawPin(p, Brushes.DeepSkyBlue, null);

        if (meditatePt != null) DrawPin(meditatePt, ImmortalUi.GoldBrush, "Tọa");
        if (sitPt != null) DrawPin(sitPt, Brushes.Violet, "Ngồi");
    }

    void DrawPin(NormalizedPoint p, Brush color, string? label)
    {
        double px = p.X * editorCanvas.Width;
        double py = p.Y * editorCanvas.Height;
        var dot = new Ellipse { Width = 11, Height = 11, Fill = color, Stroke = Brushes.White, StrokeThickness = 1.4 };
        Canvas.SetLeft(dot, px - 5.5);
        Canvas.SetTop(dot, py - 5.5);
        editorCanvas.Children.Add(dot);

        if (!string.IsNullOrEmpty(label))
        {
            var tag = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(190, 24, 16, 44)),
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(5, 1, 5, 1),
                Child = new TextBlock { Text = label, Foreground = Brushes.White, FontSize = 10.5, FontWeight = FontWeights.SemiBold }
            };
            Canvas.SetLeft(tag, px + 8);
            Canvas.SetTop(tag, py - 9);
            editorCanvas.Children.Add(tag);
        }
    }

    async Task PreviewAsync()
    {
        if (previewing) { previewing = false; previewPet.Visibility = Visibility.Collapsed; return; }
        var route = new List<(NormalizedPoint Pt, Pose Pose)>();
        foreach (var p in walkPoly) route.Add((p, Pose.Walk));
        foreach (var p in flyPts) route.Add((p, Pose.Fly));
        if (meditatePt != null) route.Add((meditatePt, Pose.Meditation));
        if (sitPt != null) route.Add((sitPt, Pose.Sit));

        if (route.Count < 2)
        {
            statusText.Text = "Hãy đặt ít nhất 2 điểm (Đi bộ, Bay, Tọa hoặc Ngồi) để xem trước.";
            return;
        }

        previewing = true;
        previewPet.Visibility = Visibility.Visible;
        previewPet.HorizontalAlignment = HorizontalAlignment.Left;
        previewPet.VerticalAlignment = VerticalAlignment.Top;
        statusText.Text = "Đang xem trước Tiểu Thanh Y hoạt động theo các khu vực đã chọn...";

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

    void SaveScene()
    {
        string rawName = string.IsNullOrWhiteSpace(nameBox.Text) ? "Tiên cảnh của tôi" : nameBox.Text.Trim();
        string safeId = new string(rawName.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray()).Trim('-');
        if (string.IsNullOrWhiteSpace(safeId)) safeId = "custom-scene";

        var finalPoly = walkPoly.Count >= 3
            ? walkPoly.ToList()
            : [new(0.28, 0.72), new(0.76, 0.72), new(0.76, 0.87), new(0.28, 0.87)];

        var finalSpots = new List<SceneSpot>();
        if (meditatePt != null)
            finalSpots.Add(new SceneSpot { Id = "custom-meditate", Name = "Điểm Tọa", Kind = SceneSpotKind.Meditate, X = meditatePt.X, Y = meditatePt.Y });
        if (sitPt != null)
            finalSpots.Add(new SceneSpot { Id = "custom-sit", Name = "Điểm Ngồi", Kind = SceneSpotKind.Sit, X = sitPt.X, Y = sitPt.Y });
        if (flyPts.Count > 0)
            finalSpots.Add(new SceneSpot { Id = "custom-fly", Name = "Điểm Bay", Kind = SceneSpotKind.SwordMount, X = flyPts[^1].X, Y = flyPts[^1].Y });
        if (finalSpots.Count == 0)
            finalSpots.Add(new SceneSpot { Id = "custom-meditate", Name = "Điểm Tọa", Kind = SceneSpotKind.Meditate, X = 0.52, Y = 0.78 });

        var def = new SceneDefinition
        {
            Id = safeId,
            Name = rawName,
            Description = "Tiên cảnh phân chia khu vực từ Scene Editor.",
            DesignWidth = 1920,
            DesignHeight = 1080,
            UnlockRealmIndex = 0,
            Layers = [new SceneLayerConfig { Id = "bg", Kind = SceneLayerKind.Background, ZIndex = 0 }],
            WalkablePolygons = [new ScenePolygon { Id = "walk-run", Points = finalPoly }],
            FlightRoutes = flyPts.Count >= 2 ? [new ScenePath { Id = "fly-route", IsFlightRoute = true, Points = flyPts.ToList() }] : [],
            Spots = finalSpots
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
