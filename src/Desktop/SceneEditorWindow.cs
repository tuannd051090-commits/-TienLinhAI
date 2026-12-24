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
    enum ZoneTool { WalkRun, Fly, Stand, Meditate, Sleep, Sit, Read }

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

    readonly Dictionary<ZoneTool, List<List<NormalizedPoint>>> completedZones = new()
    {
        [ZoneTool.WalkRun] = [],
        [ZoneTool.Fly] = [],
        [ZoneTool.Stand] = [],
        [ZoneTool.Meditate] = [],
        [ZoneTool.Sleep] = [],
        [ZoneTool.Sit] = [],
        [ZoneTool.Read] = []
    };
    readonly List<NormalizedPoint> currentPoints = [];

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

        Title = "Scene Editor • Khoanh nhiều khu vực";
        Width = 620;
        SizeToContent = SizeToContent.Height;
        ImmortalUi.CreateCard(this, "Scene Editor", out var body, "Khoanh vùng → Bấm '+ Lưu vùng & Vẽ tiếp' để thêm nhiều khu vực khác nhau", panelKey: "scene-editor");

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
            var btn = ImmortalUi.PillButton(label, t == mode, (_, _) => SelectTool(t), 11);
            btn.Margin = new Thickness(0, 0, 5, 4);
            toolButtons[t] = btn;
            toolRow.Children.Add(btn);
        }
        AddTool("Đi bộ (Xanh lá)", ZoneTool.WalkRun);
        AddTool("Vùng bay (Xanh dương)", ZoneTool.Fly);
        AddTool("Đứng (Cam)", ZoneTool.Stand);
        AddTool("Đả tọa (Vàng)", ZoneTool.Meditate);
        AddTool("Ngủ (Tím)", ZoneTool.Sleep);
        AddTool("Ngồi (Hồng)", ZoneTool.Sit);
        AddTool("Đọc sách (Ngọc)", ZoneTool.Read);

        var nextZoneBtn = ImmortalUi.PillButton("+ Lưu vùng & Vẽ tiếp", true, (_, _) => CommitCurrentZoneAndStartNext(), 11);
        nextZoneBtn.Margin = new Thickness(4, 0, 5, 4);
        var undoBtn = ImmortalUi.PillButton("Hoàn tác", false, (_, _) => UndoLast(), 11);
        undoBtn.Margin = new Thickness(0, 0, 5, 4);
        var clearZoneBtn = ImmortalUi.PillButton("Xóa loại này", false, (_, _) => { currentPoints.Clear(); completedZones[mode].Clear(); Redraw(); }, 11);
        clearZoneBtn.Margin = new Thickness(0, 0, 5, 4);
        var clearAllBtn = ImmortalUi.PillButton("Xóa hết", false, (_, _) => ClearAll(), 11);
        clearAllBtn.Margin = new Thickness(0, 0, 0, 4);
        toolRow.Children.Add(nextZoneBtn);
        toolRow.Children.Add(undoBtn);
        toolRow.Children.Add(clearZoneBtn);
        toolRow.Children.Add(clearAllBtn);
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

    void CommitCurrentZoneSilently()
    {
        if (currentPoints.Count == 0) return;
        completedZones[mode].Add(currentPoints.ToList());
        currentPoints.Clear();
    }

    void CommitCurrentZoneAndStartNext()
    {
        if (currentPoints.Count < 1)
        {
            statusText.Text = $"Hãy nhấp ít nhất 1 điểm cho vùng [{ZoneLabel(mode)}] trước khi thêm vùng mới.";
            return;
        }
        completedZones[mode].Add(currentPoints.ToList());
        currentPoints.Clear();
        Redraw();
        statusText.Text = $"Đã chốt vùng [{ZoneLabel(mode)}] #{completedZones[mode].Count}. Bạn có thể khoanh tiếp vùng mới ngay!";
    }

    void SelectTool(ZoneTool t)
    {
        if (t != mode) CommitCurrentZoneSilently();
        mode = t;
        foreach (var kv in toolButtons)
            kv.Value.BorderBrush = kv.Key == t ? ImmortalUi.GoldBrush : ImmortalUi.ItemBorder;

        statusText.Text = $"Đang khoanh [{ZoneLabel(t)}] (đã có {completedZones[t].Count} vùng). Nhấp lên nền để vẽ, bấm '+ Lưu vùng & Vẽ tiếp' để thêm vùng khác.";
        Redraw();
    }

    static string ZoneLabel(ZoneTool t) => t switch
    {
        ZoneTool.WalkRun => "Đi bộ",
        ZoneTool.Fly => "Bay",
        ZoneTool.Stand => "Đứng",
        ZoneTool.Meditate => "Đả tọa",
        ZoneTool.Sleep => "Ngủ",
        ZoneTool.Sit => "Ngồi",
        ZoneTool.Read => "Đọc sách",
        _ => ""
    };

    static Color ZoneColor(ZoneTool t) => t switch
    {
        ZoneTool.WalkRun => Color.FromRgb(120, 240, 150),
        ZoneTool.Fly => Color.FromRgb(70, 190, 255),
        ZoneTool.Stand => Color.FromRgb(255, 178, 92),
        ZoneTool.Meditate => Color.FromRgb(248, 214, 118),
        ZoneTool.Sleep => Color.FromRgb(186, 148, 255),
        ZoneTool.Sit => Color.FromRgb(255, 160, 206),
        ZoneTool.Read => Color.FromRgb(110, 232, 212),
        _ => Colors.White
    };

    void UndoLast()
    {
        if (currentPoints.Count > 0)
        {
            currentPoints.RemoveAt(currentPoints.Count - 1);
        }
        else if (completedZones[mode].Count > 0)
        {
            completedZones[mode].RemoveAt(completedZones[mode].Count - 1);
        }
        Redraw();
    }

    void ClearAll()
    {
        currentPoints.Clear();
        foreach (var list in completedZones.Values) list.Clear();
        Redraw();
        statusText.Text = "Đã xóa toàn bộ các vùng đã khoanh.";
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
        currentPoints.Add(new NormalizedPoint(nx, ny));
        statusText.Text = $"Vùng [{ZoneLabel(mode)}] đang vẽ: {currentPoints.Count} điểm (bấm '+ Lưu vùng & Vẽ tiếp' để tách vùng mới).";
        Redraw();
    }

    void Redraw()
    {
        editorCanvas.Children.Clear();
        foreach (var kv in completedZones)
        {
            for (int i = 0; i < kv.Value.Count; i++)
                DrawSinglePolygon(kv.Key, kv.Value[i], $"{ZoneLabel(kv.Key)} #{i + 1}");
        }
        if (currentPoints.Count > 0)
            DrawSinglePolygon(mode, currentPoints, $"{ZoneLabel(mode)} (đang vẽ)");
    }

    void DrawSinglePolygon(ZoneTool tool, List<NormalizedPoint> pts, string labelText)
    {
        if (pts.Count == 0) return;
        var col = ZoneColor(tool);
        var stroke = new SolidColorBrush(col);

        if (pts.Count >= 2)
        {
            editorCanvas.Children.Add(new Polygon
            {
                Stroke = stroke,
                StrokeThickness = 2,
                Fill = new SolidColorBrush(Color.FromArgb(55, col.R, col.G, col.B)),
                Points = new PointCollection(pts.Select(p => new Point(p.X * editorCanvas.Width, p.Y * editorCanvas.Height)))
            });
        }

        foreach (var p in pts)
        {
            var dot = new Ellipse { Width = 8, Height = 8, Fill = stroke, Stroke = Brushes.White, StrokeThickness = 1.2 };
            Canvas.SetLeft(dot, p.X * editorCanvas.Width - 4);
            Canvas.SetTop(dot, p.Y * editorCanvas.Height - 4);
            editorCanvas.Children.Add(dot);
        }

        double cx = pts.Average(p => p.X) * editorCanvas.Width;
        double cy = pts.Average(p => p.Y) * editorCanvas.Height;
        var tag = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(195, 22, 16, 44)),
            BorderBrush = stroke,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(5),
            Padding = new Thickness(5, 1, 5, 1),
            Child = new TextBlock { Text = labelText, Foreground = Brushes.White, FontSize = 10, FontWeight = FontWeights.SemiBold }
        };
        Canvas.SetLeft(tag, Math.Clamp(cx - 24, 4, editorCanvas.Width - 88));
        Canvas.SetTop(tag, Math.Clamp(cy - 10, 4, editorCanvas.Height - 24));
        editorCanvas.Children.Add(tag);
    }

    static NormalizedPoint? Centroid(List<NormalizedPoint> pts)
    {
        if (pts.Count == 0) return null;
        return new(Math.Round(pts.Average(p => p.X), 3), Math.Round(pts.Average(p => p.Y), 3));
    }

    List<List<NormalizedPoint>> AllPolygonsFor(ZoneTool tool)
    {
        var all = new List<List<NormalizedPoint>>(completedZones[tool]);
        if (tool == mode && currentPoints.Count > 0)
            all.Add(currentPoints.ToList());
        return all;
    }

    async Task PreviewAsync()
    {
        if (previewing) { previewing = false; previewPet.Visibility = Visibility.Collapsed; return; }
        var route = new List<(NormalizedPoint Pt, Pose Pose)>();
        foreach (var poly in AllPolygonsFor(ZoneTool.WalkRun))
            foreach (var p in poly) route.Add((p, Pose.Walk));
        foreach (var poly in AllPolygonsFor(ZoneTool.Fly))
            foreach (var p in poly) route.Add((p, Pose.Fly));
        foreach (var poly in AllPolygonsFor(ZoneTool.Stand))
            if (Centroid(poly) is NormalizedPoint stp) route.Add((stp, Pose.Idle));
        foreach (var poly in AllPolygonsFor(ZoneTool.Meditate))
            if (Centroid(poly) is NormalizedPoint mp) route.Add((mp, Pose.Meditation));
        foreach (var poly in AllPolygonsFor(ZoneTool.Sleep))
            if (Centroid(poly) is NormalizedPoint slp) route.Add((slp, Pose.Sleep));
        foreach (var poly in AllPolygonsFor(ZoneTool.Sit))
            if (Centroid(poly) is NormalizedPoint sp) route.Add((sp, Pose.Sit));
        foreach (var poly in AllPolygonsFor(ZoneTool.Read))
            if (Centroid(poly) is NormalizedPoint rp) route.Add((rp, Pose.ReadBook));

        if (route.Count < 2)
        {
            statusText.Text = "Hãy khoanh ít nhất 2 điểm/vùng để xem trước Thanh Y.";
            return;
        }

        previewing = true;
        previewPet.Visibility = Visibility.Visible;
        previewPet.HorizontalAlignment = HorizontalAlignment.Left;
        previewPet.VerticalAlignment = VerticalAlignment.Top;
        statusText.Text = "Đang xem trước Tiểu Thanh Y di chuyển qua tất cả các khu vực đã khoanh...";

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
        CommitCurrentZoneSilently();
        string rawName = string.IsNullOrWhiteSpace(nameBox.Text) ? "Tiên cảnh của tôi" : nameBox.Text.Trim();
        string safeId = new string(rawName.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray()).Trim('-');
        if (string.IsNullOrWhiteSpace(safeId)) safeId = "custom-scene";

        var walkPolys = completedZones[ZoneTool.WalkRun]
            .Where(p => p.Count >= 3)
            .Select((p, idx) => new ScenePolygon { Id = $"walk-run-{idx + 1}", Points = p.ToList() })
            .ToList();
        if (walkPolys.Count == 0)
            walkPolys.Add(new ScenePolygon { Id = "walk-run-default", Points = [new(0.28, 0.72), new(0.76, 0.72), new(0.76, 0.87), new(0.28, 0.87)] });

        var flyRoutes = completedZones[ZoneTool.Fly]
            .Where(p => p.Count >= 2)
            .Select((p, idx) => new ScenePath { Id = $"fly-zone-{idx + 1}", IsFlightRoute = true, Points = p.ToList() })
            .ToList();

        var finalSpots = new List<SceneSpot>();
        var activityZones = new List<SceneZonePolygon>();
        void AddZones(ZoneTool tool, SceneSpotKind kind, string label)
        {
            var list = completedZones[tool];
            for (int i = 0; i < list.Count; i++)
            {
                var pts = list[i];
                if (pts.Count == 0) continue;
                var c = Centroid(pts)!;
                finalSpots.Add(new SceneSpot { Id = $"zone-{kind.ToString().ToLowerInvariant()}-{i + 1}", Name = $"{label} #{i + 1}", Kind = kind, X = c.X, Y = c.Y });
                if (pts.Count >= 3)
                    activityZones.Add(new SceneZonePolygon { Id = $"zone-{kind.ToString().ToLowerInvariant()}-{i + 1}", Kind = kind, Points = pts.ToList() });
            }
        }
        AddZones(ZoneTool.Stand, SceneSpotKind.Stand, "Vùng Đứng");
        AddZones(ZoneTool.Meditate, SceneSpotKind.Meditate, "Vùng Đả tọa");
        AddZones(ZoneTool.Sleep, SceneSpotKind.Sleep, "Vùng Ngủ");
        AddZones(ZoneTool.Sit, SceneSpotKind.Sit, "Vùng Ngồi");
        AddZones(ZoneTool.Read, SceneSpotKind.Read, "Vùng Đọc sách");
        if (flyRoutes.Count > 0)
            finalSpots.Add(new SceneSpot { Id = "zone-fly", Name = "Vùng bay", Kind = SceneSpotKind.SwordMount, X = flyRoutes[0].Points[^1].X, Y = flyRoutes[0].Points[^1].Y });
        if (finalSpots.Count == 0)
            finalSpots.Add(new SceneSpot { Id = "default-meditate", Name = "Đả tọa", Kind = SceneSpotKind.Meditate, X = 0.52, Y = 0.78 });

        var def = new SceneDefinition
        {
            Id = safeId,
            Name = rawName,
            Description = "Tiên cảnh nhiều khu vực từ Scene Editor.",
            DesignWidth = 1920,
            DesignHeight = 1080,
            UnlockRealmIndex = 0,
            Layers = [new SceneLayerConfig { Id = "bg", Kind = SceneLayerKind.Background, ZIndex = 0 }],
            WalkablePolygons = walkPolys,
            FlightRoutes = flyRoutes,
            Spots = finalSpots,
            ActivityZones = activityZones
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
        Redraw();
        statusText.Text = $"Đã lưu & áp dụng \"{rawName}\"!";
    }
}
#endif
