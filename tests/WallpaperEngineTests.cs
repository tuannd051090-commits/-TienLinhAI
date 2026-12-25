using System.IO;
using System.Net.Http;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Xunit;

namespace TienLinh.Tests;

public sealed class WallpaperEngineTests
{
    sealed class FakeRunner : IWallpaperCommandRunner
    {
        public List<(string Exe, string Args)> Commands { get; } = [];
        public bool Succeed { get; set; } = true;

        public Task<WallpaperCommandResult> RunAsync(string executablePath, string arguments, CancellationToken ct = default)
        {
            Commands.Add((executablePath, arguments));
            return Task.FromResult(new WallpaperCommandResult(Succeed, Succeed ? 0 : 1, Succeed ? "" : "fail"));
        }
    }

    sealed class FakeWindowsWallpaper : IWindowsWallpaperService
    {
        public string? Current { get; set; } = @"C:\Windows\Web\Wallpaper\Windows\img0.jpg";
        public string? LastSet { get; private set; }
        public string? GetCurrentWallpaperPath() => Current;
        public bool SetWallpaperPath(string? path)
        {
            LastSet = path;
            Current = path;
            return !string.IsNullOrWhiteSpace(path);
        }
    }

    [Fact]
    public void MediaDetector_DetectsSupportedFormats()
    {
        Assert.Equal(WallpaperMediaKind.Mp4, WallpaperMediaDetector.Detect("scene.mp4"));
        Assert.Equal(WallpaperMediaKind.WebM, WallpaperMediaDetector.Detect("scene.webm"));
        Assert.Equal(WallpaperMediaKind.Gif, WallpaperMediaDetector.Detect("scene.gif"));
        Assert.Equal(WallpaperMediaKind.HtmlCanvas, WallpaperMediaDetector.Detect("index.html"));
        Assert.Equal(WallpaperMediaKind.Image, WallpaperMediaDetector.Detect("bg.png"));
        Assert.Equal(WallpaperMediaKind.Unknown, WallpaperMediaDetector.Detect("script.exe"));
        Assert.True(WallpaperMediaDetector.IsSupportedImportExtension("a.mp4"));
        Assert.False(WallpaperMediaDetector.IsSupportedImportExtension("a.exe"));
    }

    [Fact]
    public async Task LivelyAdapter_ApplyPauseResumeVolumeAndRestore_WorkCleanly()
    {
        string temp = Path.Combine(Path.GetTempPath(), "TienLinhWpTest-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try
        {
            string fakeExe = Path.Combine(temp, "Lively.exe");
            await File.WriteAllTextAsync(fakeExe, "stub");

            string dataDir = Path.Combine(temp, "LivelyData");
            Directory.CreateDirectory(dataDir);
            string prevInfo = Path.Combine(temp, "PrevWp", "LivelyInfo.json");
            Directory.CreateDirectory(Path.GetDirectoryName(prevInfo)!);
            await File.WriteAllTextAsync(prevInfo, "{}");

            await File.WriteAllTextAsync(
                Path.Combine(dataDir, "WallpaperLayout.json"),
                JsonSerializer.Serialize(new[]
                {
                    new { LivelyScreen = new { Index = 1 }, LivelyInfoPath = prevInfo }
                }));

            string mediaFile = Path.Combine(temp, "demo.mp4");
            await File.WriteAllTextAsync(mediaFile, "mp4");

            string origWall = Path.Combine(temp, "orig.jpg");
            await File.WriteAllTextAsync(origWall, "jpg");

            var runner = new FakeRunner();
            var winWp = new FakeWindowsWallpaper { Current = origWall };
            using var adapter = new LivelyWallpaperAdapter(
                customExecutablePath: fakeExe,
                commandRunner: runner,
                windowsWallpaperService: winWp,
                isRunningCheck: () => true,
                processStarter: _ => true,
                livelyDataDirectory: dataDir,
                stagingDirectory: Path.Combine(temp, "Staging"));

            Assert.True(adapter.IsAvailable);
            Assert.True(await adapter.ApplyAsync(mediaFile, monitorIndex: 1, WallpaperLayoutMode.PerMonitor));
            Assert.Contains(runner.Commands, c => c.Args == "app --layout per");
            Assert.Contains(runner.Commands, c => c.Args.StartsWith("setwp --file \"") && c.Args.EndsWith("--monitor 1"));

            Assert.True(await adapter.PauseAsync());
            Assert.True(adapter.IsPaused);
            Assert.Contains(runner.Commands, c => c.Args == "app --play false");

            Assert.True(await adapter.ResumeAsync());
            Assert.False(adapter.IsPaused);
            Assert.Contains(runner.Commands, c => c.Args == "app --play true");

            Assert.True(await adapter.SetVolumeAsync(150));
            Assert.Contains(runner.Commands, c => c.Args == "app --volume 100");

            Assert.True(await adapter.RestoreOriginalAsync());
            Assert.Contains(runner.Commands, c => c.Args == "closewp --monitor -1");
            Assert.Equal(origWall, winWp.LastSet);
        }
        finally
        {
            Directory.Delete(temp, true);
        }
    }

    [Fact]
    public async Task LivelyAdapter_ImportCustomHtml_GeneratesLivelyInfo()
    {
        string temp = Path.Combine(Path.GetTempPath(), "TienLinhWpImport-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try
        {
            string fakeExe = Path.Combine(temp, "Lively.exe");
            await File.WriteAllTextAsync(fakeExe, "stub");
            string html = Path.Combine(temp, "cloud-scene.html");
            await File.WriteAllTextAsync(html, "<html><body><canvas></canvas></body></html>");

            using var adapter = new LivelyWallpaperAdapter(
                customExecutablePath: fakeExe,
                commandRunner: new FakeRunner(),
                windowsWallpaperService: new FakeWindowsWallpaper(),
                isRunningCheck: () => true);

            string libDir = Path.Combine(temp, "Library");
            string? imported = await adapter.ImportCustomWallpaperAsync(html, libDir);
            Assert.NotNull(imported);
            Assert.True(Directory.Exists(imported));
            Assert.True(File.Exists(Path.Combine(imported!, "LivelyInfo.json")));
            Assert.True(File.Exists(Path.Combine(imported!, "cloud-scene.html")));
        }
        finally
        {
            Directory.Delete(temp, true);
        }
    }

    [Fact]
    public async Task WallpaperSyncBridge_RequiresTokenAndBroadcastsState()
    {
        using var bridge = new WallpaperSyncBridge();
        bridge.Start();
        Assert.True(bridge.IsListening);
        Assert.True(bridge.Port > 0);

        using var http = new HttpClient();
        var unauth = await http.GetAsync($"http://127.0.0.1:{bridge.Port}/health");
        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, unauth.StatusCode);

        var auth = await http.GetAsync($"http://127.0.0.1:{bridge.Port}/health?token={bridge.Token}");
        Assert.Equal(System.Net.HttpStatusCode.OK, auth.StatusCode);

        using var ws = new ClientWebSocket();
        await ws.ConnectAsync(new Uri($"{bridge.WebSocketUrl}?token={bridge.Token}"), CancellationToken.None);

        // Wait briefly for server to register client
        for (int i = 0; i < 20 && bridge.ConnectedClientCount == 0; i++)
            await Task.Delay(25);
        Assert.Equal(1, bridge.ConnectedClientCount);

        var packet = new WallpaperSyncPacket(
            123456, "Fly", 500, 300, 120, -20, 15, 0,
            1, 1920, 1080, 4, 3, "WanJian", 123000, 3.0, "#b894ff", 0.9, false);

        await bridge.BroadcastAsync(packet);

        byte[] buf = new byte[4096];
        var res = await ws.ReceiveAsync(buf, CancellationToken.None);
        string json = Encoding.UTF8.GetString(buf, 0, res.Count);
        var received = JsonSerializer.Deserialize<WallpaperSyncPacket>(json);

        Assert.NotNull(received);
        Assert.Equal("Fly", received!.Pose);
        Assert.Equal("WanJian", received.ActiveSpell);
        Assert.Equal(1920, received.ScreenWidth);

        await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None);
    }

    [Fact]
    public void Store_PersistsWallpaperSettings()
    {
        string dbFile = Path.Combine(Path.GetTempPath(), $"wp-store-{Guid.NewGuid():N}.db");
        try
        {
            using (var store = new Store(dbFile))
            {
                var p = new Progress();
                p.Wallpaper.Enabled = true;
                p.Wallpaper.Volume = 35;
                p.Wallpaper.Layout = WallpaperLayoutMode.Span;
                p.Wallpaper.CustomWallpapers.Add(@"C:\Wallpapers\thanhvan.mp4");
                store.Save(p);
            }
            using (var store = new Store(dbFile))
            {
                var loaded = store.Load();
                Assert.True(loaded.Wallpaper.Enabled);
                Assert.Equal(35, loaded.Wallpaper.Volume);
                Assert.Equal(WallpaperLayoutMode.Span, loaded.Wallpaper.Layout);
                Assert.Single(loaded.Wallpaper.CustomWallpapers);
            }
        }
        finally
        {
            if (File.Exists(dbFile)) File.Delete(dbFile);
        }
    }

    [Fact]
    public void WorkerWWallpaperEngine_RestoreOriginal_DoesNotDeadlockOnStaThread()
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                using var engine = new WorkerWWallpaperEngine(new FakeWindowsWallpaper());
                Assert.True(engine.RestoreOriginalAsync().GetAwaiter().GetResult());
                engine.Dispose();
            }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(5)), "WorkerWWallpaperEngine.RestoreOriginalAsync deadlocked on STA thread");
        if (error != null) throw error;
    }
}
