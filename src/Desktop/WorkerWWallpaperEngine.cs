#if NET10_0_OR_GREATER
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Forms = System.Windows.Forms;

namespace TienLinh;

public sealed class WorkerWWallpaperEngine : IWallpaperEngine
{
    readonly IWindowsWallpaperService windowsWallpaper;
    readonly List<Window> hostWindows = [];
    readonly List<WebView2> webViews = [];
    string? originalWallpaperPath;
    bool disposed;

    public string EngineName => "TienLinh WorkerW WebView2";
    public string? ExecutablePath => "Built-in WorkerW + WebView2";
    public bool IsAvailable => true;
    public bool IsRunning => hostWindows.Count > 0;
    public bool IsPaused { get; private set; }
    public string? UnavailableReason => null;

    public WorkerWWallpaperEngine(IWindowsWallpaperService? windowsWallpaperService = null)
    {
        windowsWallpaper = windowsWallpaperService ?? new WindowsWallpaperService();
    }

    public WallpaperMediaKind DetectMediaKind(string? path) => WallpaperMediaDetector.Detect(path);

    public IReadOnlyList<WallpaperDisplayInfo> GetDisplays()
    {
        var screens = Forms.Screen.AllScreens;
        var list = new List<WallpaperDisplayInfo>(screens.Length);
        for (int i = 0; i < screens.Length; i++)
        {
            var s = screens[i];
            list.Add(new WallpaperDisplayInfo(i + 1, s.DeviceName, s.Bounds.X, s.Bounds.Y, s.Bounds.Width, s.Bounds.Height, s.Primary));
        }
        return list;
    }

    public Task<bool> EnsureStartedAsync(CancellationToken ct = default) => Task.FromResult(true);

    public async Task<bool> ApplyAsync(
        string sourcePath,
        int monitorIndex = -1,
        WallpaperLayoutMode layout = WallpaperLayoutMode.PerMonitor,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(sourcePath)) return false;
        if (!File.Exists(sourcePath) && !Directory.Exists(sourcePath)) return false;

        originalWallpaperPath ??= windowsWallpaper.GetCurrentWallpaperPath();

        string targetUri = ResolveTargetUri(sourcePath);
        if (string.IsNullOrWhiteSpace(targetUri)) return false;

        await Application.Current.Dispatcher.InvokeAsync(async () =>
        {
            CloseHostsInternal();
            nint workerW = ResolveWorkerW();
            if (workerW == 0) return;

            var screens = Forms.Screen.AllScreens;
            IEnumerable<Forms.Screen> targets = layout == WallpaperLayoutMode.Span
                ? [screens[0]]
                : monitorIndex > 0 && monitorIndex <= screens.Length
                    ? [screens[monitorIndex - 1]]
                    : screens;

            string userDataDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "TienLinhAI",
                "WebView2");
            Directory.CreateDirectory(userDataDir);
            var env = await CoreWebView2Environment.CreateAsync(null, userDataDir);

            foreach (var scr in targets)
            {
                var bounds = layout == WallpaperLayoutMode.Span
                    ? Forms.SystemInformation.VirtualScreen
                    : scr.Bounds;

                var web = new WebView2();
                var win = new Window
                {
                    WindowStyle = WindowStyle.None,
                    ResizeMode = ResizeMode.NoResize,
                    ShowInTaskbar = false,
                    ShowActivated = false,
                    Background = System.Windows.Media.Brushes.Black,
                    Content = web,
                    Left = bounds.Left,
                    Top = bounds.Top,
                    Width = bounds.Width,
                    Height = bounds.Height
                };

                win.Loaded += (_, _) =>
                {
                    nint hwnd = new WindowInteropHelper(win).Handle;
                    int ex = GetWindowLong(hwnd, -20);
                    SetWindowLong(hwnd, -20, ex | 0x00000080 | 0x08000000 | 0x00000020); // TOOLWINDOW | NOACTIVATE | TRANSPARENT
                    ShowWindow(workerW, 5); // SW_SHOW
                    SetParent(hwnd, workerW);

                    var pt = new POINT { X = bounds.Left, Y = bounds.Top };
                    ScreenToClient(workerW, ref pt);
                    SetWindowPos(hwnd, 0, pt.X, pt.Y, bounds.Width, bounds.Height, 0x0014 | 0x0040);
                };

                hostWindows.Add(win);
                webViews.Add(web);
                win.Show();

                await web.EnsureCoreWebView2Async(env);
                web.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
                web.CoreWebView2.Settings.AreDevToolsEnabled = false;
                web.CoreWebView2.IsMuted = true;
                web.Source = new Uri(targetUri);
            }
        }).Task.Unwrap().ConfigureAwait(false);

        IsPaused = false;
        return hostWindows.Count > 0;
    }

    public async Task<bool> PauseAsync(CancellationToken ct = default)
    {
        IsPaused = true;
        await Application.Current.Dispatcher.InvokeAsync(async () =>
        {
            foreach (var w in webViews)
            {
                try
                {
                    if (w.CoreWebView2 != null)
                        await w.CoreWebView2.ExecuteScriptAsync("document.querySelectorAll('video').forEach(v=>v.pause());");
                }
                catch { }
            }
        }).Task.Unwrap().ConfigureAwait(false);
        return true;
    }

    public async Task<bool> ResumeAsync(CancellationToken ct = default)
    {
        IsPaused = false;
        await Application.Current.Dispatcher.InvokeAsync(async () =>
        {
            foreach (var w in webViews)
            {
                try
                {
                    if (w.CoreWebView2 != null)
                        await w.CoreWebView2.ExecuteScriptAsync("document.querySelectorAll('video').forEach(v=>v.play());");
                }
                catch { }
            }
        }).Task.Unwrap().ConfigureAwait(false);
        return true;
    }

    public async Task<bool> SetVolumeAsync(int volume, CancellationToken ct = default)
    {
        int clamped = Math.Clamp(volume, 0, 100);
        await Application.Current.Dispatcher.InvokeAsync(async () =>
        {
            foreach (var w in webViews)
            {
                try
                {
                    if (w.CoreWebView2 != null)
                    {
                        w.CoreWebView2.IsMuted = clamped == 0;
                        double v = clamped / 100.0;
                        await w.CoreWebView2.ExecuteScriptAsync($"document.querySelectorAll('video').forEach(x=>x.volume={v.ToString(System.Globalization.CultureInfo.InvariantCulture)});");
                    }
                }
                catch { }
            }
        }).Task.Unwrap().ConfigureAwait(false);
        return true;
    }

    public async Task<bool> CloseWallpaperAsync(int monitorIndex = -1, CancellationToken ct = default)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher == null || dispatcher.CheckAccess())
            CloseHostsInternal();
        else
            await dispatcher.InvokeAsync(CloseHostsInternal);
        IsPaused = false;
        return true;
    }

    public async Task<bool> RestoreOriginalAsync(CancellationToken ct = default)
    {
        await CloseWallpaperAsync(-1, ct).ConfigureAwait(false);
        if (!string.IsNullOrWhiteSpace(originalWallpaperPath) && File.Exists(originalWallpaperPath))
            windowsWallpaper.SetWallpaperPath(originalWallpaperPath);
        return true;
    }

    public async Task<string?> ImportCustomWallpaperAsync(string sourceFileOrDirectory, string libraryDirectory, CancellationToken ct = default)
    {
        using var helper = new LivelyWallpaperAdapter();
        return await helper.ImportCustomWallpaperAsync(sourceFileOrDirectory, libraryDirectory, ct).ConfigureAwait(false);
    }

    void CloseHostsInternal()
    {
        foreach (var w in webViews)
        {
            try { w.Dispose(); } catch { }
        }
        webViews.Clear();
        foreach (var win in hostWindows)
        {
            try { win.Close(); } catch { }
        }
        hostWindows.Clear();
    }

    static string ResolveTargetUri(string sourcePath)
    {
        if (Directory.Exists(sourcePath))
        {
            string html = Path.Combine(sourcePath, "index.html");
            if (File.Exists(html)) return new Uri(Path.GetFullPath(html)).AbsoluteUri;
        }

        var kind = WallpaperMediaDetector.Detect(sourcePath);
        if (kind == WallpaperMediaKind.HtmlCanvas && File.Exists(sourcePath))
            return new Uri(Path.GetFullPath(sourcePath)).AbsoluteUri;

        if (kind is WallpaperMediaKind.Mp4 or WallpaperMediaKind.WebM or WallpaperMediaKind.Gif or WallpaperMediaKind.Image)
        {
            string stageDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "TienLinhAI",
                "WallpaperStaging");
            Directory.CreateDirectory(stageDir);
            string mediaUri = new Uri(Path.GetFullPath(sourcePath)).AbsoluteUri;
            string body = kind is WallpaperMediaKind.Mp4 or WallpaperMediaKind.WebM
                ? $"<video src=\"{mediaUri}\" autoplay loop muted playsinline style=\"width:100vw;height:100vh;object-fit:cover\"></video>"
                : $"<img src=\"{mediaUri}\" style=\"width:100vw;height:100vh;object-fit:cover\"/>";
            string htmlFile = Path.Combine(stageDir, "media-host.html");
            File.WriteAllText(htmlFile, $"<!DOCTYPE html><html><body style=\"margin:0;overflow:hidden;background:#000\">{body}</body></html>");
            return new Uri(htmlFile).AbsoluteUri;
        }

        return "";
    }

    static nint ResolveWorkerW()
    {
        nint progman = FindWindow("Progman", null);
        if (progman != 0)
        {
            SendMessageTimeout(progman, 0x052C, new nint(0xD), new nint(1), 0, 1000, out _);
            SendMessageTimeout(progman, 0x052C, 0, 0, 0, 1000, out _);
        }

        nint workerW = 0;
        EnumWindows((topHandle, _) =>
        {
            nint shell = FindWindowEx(topHandle, 0, "SHELLDLL_DefView", null);
            if (shell != 0)
            {
                workerW = FindWindowEx(0, topHandle, "WorkerW", null);
                if (workerW == 0 && progman != 0)
                    workerW = FindWindowEx(progman, 0, "WorkerW", null);
                return false;
            }
            return true;
        }, 0);

        return workerW != 0 ? workerW : progman;
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher == null || dispatcher.CheckAccess())
            CloseHostsInternal();
        else
            dispatcher.Invoke(CloseHostsInternal);
    }

    delegate bool EnumWindowsProc(nint hWnd, nint lParam);
    [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern nint FindWindow(string cls, string? title);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern nint FindWindowEx(nint parent, nint childAfter, string cls, string? title);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, nint lParam);
    [DllImport("user32.dll")] static extern nint SendMessageTimeout(nint hWnd, uint msg, nint wParam, nint lParam, uint flags, uint timeout, out nint result);
    [DllImport("user32.dll")] static extern nint SetParent(nint hWndChild, nint hWndNewParent);
    [DllImport("user32.dll")] static extern bool ShowWindow(nint hWnd, int nCmdShow);
    [DllImport("user32.dll")] static extern bool ScreenToClient(nint hWnd, ref POINT lpPoint);
    [DllImport("user32.dll")] static extern bool SetWindowPos(nint hWnd, nint hWndInsertAfter, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] static extern int GetWindowLong(nint hWnd, int nIndex);
    [DllImport("user32.dll")] static extern int SetWindowLong(nint hWnd, int nIndex, int dwNewLong);
}
#endif
