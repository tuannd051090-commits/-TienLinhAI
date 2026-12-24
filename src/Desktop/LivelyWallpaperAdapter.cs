#if NET10_0_OR_GREATER
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using Forms = System.Windows.Forms;

namespace TienLinh;

public sealed class ProcessWallpaperCommandRunner : IWallpaperCommandRunner
{
    public async Task<WallpaperCommandResult> RunAsync(string executablePath, string arguments, CancellationToken ct = default)
    {
        if (!File.Exists(executablePath))
            return new(false, -1, $"Không tìm thấy {executablePath}");

        var psi = new ProcessStartInfo
        {
            FileName = executablePath,
            Arguments = arguments,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        using var proc = Process.Start(psi);
        if (proc == null)
            return new(false, -1, "Không khởi chạy được tiến trình điều khiển hình nền.");

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(10));
        try
        {
            await proc.WaitForExitAsync(timeoutCts.Token).ConfigureAwait(false);
            string err = await proc.StandardError.ReadToEndAsync(timeoutCts.Token).ConfigureAwait(false);
            return new(proc.ExitCode == 0, proc.ExitCode, err);
        }
        catch (OperationCanceledException)
        {
            return new(false, -1, "Quá thời gian chờ lệnh điều khiển hình nền.");
        }
    }
}

public sealed class WindowsWallpaperService : IWindowsWallpaperService
{
    const uint SPI_GETDESKWALLPAPER = 0x0073;
    const uint SPI_SETDESKWALLPAPER = 0x0014;
    const uint SPIF_UPDATEINIFILE = 0x01;
    const uint SPIF_SENDCHANGE = 0x02;

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool SystemParametersInfoW(uint uiAction, uint uiParam, System.Text.StringBuilder pvParam, uint fWinIni);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool SystemParametersInfoW(uint uiAction, uint uiParam, string pvParam, uint fWinIni);

    public string? GetCurrentWallpaperPath()
    {
        var sb = new System.Text.StringBuilder(1024);
        if (SystemParametersInfoW(SPI_GETDESKWALLPAPER, (uint)sb.Capacity, sb, 0))
        {
            string path = sb.ToString().TrimEnd('\0');
            return string.IsNullOrWhiteSpace(path) ? null : path;
        }
        return null;
    }

    public bool SetWallpaperPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;
        return SystemParametersInfoW(SPI_SETDESKWALLPAPER, 0, path, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
    }
}

public sealed class LivelyWallpaperAdapter : IWallpaperEngine
{
    readonly IWallpaperCommandRunner runner;
    readonly IWindowsWallpaperService windowsWallpaper;
    readonly Func<bool> isProcessRunning;
    readonly Func<string, bool> startProcess;
    readonly string livelyDataDir;
    readonly string stagingRoot;
    WallpaperSnapshot? snapshot;
    bool disposed;

    public string EngineName => "Lively Wallpaper";
    public string? ExecutablePath { get; }
    public bool IsAvailable => !string.IsNullOrWhiteSpace(ExecutablePath) && File.Exists(ExecutablePath);
    public bool IsRunning => isProcessRunning();
    public bool IsPaused { get; private set; }
    public string? UnavailableReason => IsAvailable
        ? null
        : "Chưa tìm thấy Lively Wallpaper. Hãy cài Lively Wallpaper hoặc đặt Lively.exe vào thư mục tools/Lively.";

    public LivelyWallpaperAdapter(
        string? customExecutablePath = null,
        IWallpaperCommandRunner? commandRunner = null,
        IWindowsWallpaperService? windowsWallpaperService = null,
        Func<bool>? isRunningCheck = null,
        Func<string, bool>? processStarter = null,
        string? livelyDataDirectory = null,
        string? stagingDirectory = null)
    {
        ExecutablePath = LocateLivelyExecutable(customExecutablePath);
        runner = commandRunner ?? new ProcessWallpaperCommandRunner();
        windowsWallpaper = windowsWallpaperService ?? new WindowsWallpaperService();
        isProcessRunning = isRunningCheck ?? DefaultIsLivelyRunning;
        startProcess = processStarter ?? DefaultStartLivelySilent;
        livelyDataDir = livelyDataDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Lively Wallpaper");
        stagingRoot = stagingDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TienLinhAI",
            "WallpaperStaging");
    }

    public static string? LocateLivelyExecutable(string? customPath = null)
    {
        if (!string.IsNullOrWhiteSpace(customPath) && File.Exists(customPath))
            return Path.GetFullPath(customPath);

        string[] candidates =
        [
            Path.Combine(AppContext.BaseDirectory, "tools", "Lively", "Lively.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Lively Wallpaper", "Lively.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Lively Wallpaper", "Lively.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Lively Wallpaper", "Lively.exe")
        ];
        return candidates.FirstOrDefault(File.Exists);
    }

    static bool DefaultIsLivelyRunning() =>
        Process.GetProcessesByName("Lively").Length > 0;

    static bool DefaultStartLivelySilent(string exePath)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = exePath,
                Arguments = "--showApp false",
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            };
            return Process.Start(psi) != null;
        }
        catch
        {
            return false;
        }
    }

    public WallpaperMediaKind DetectMediaKind(string? path) => WallpaperMediaDetector.Detect(path);

    public IReadOnlyList<WallpaperDisplayInfo> GetDisplays()
    {
        var screens = Forms.Screen.AllScreens;
        var list = new List<WallpaperDisplayInfo>(screens.Length);
        for (int i = 0; i < screens.Length; i++)
        {
            var s = screens[i];
            list.Add(new WallpaperDisplayInfo(
                i + 1,
                s.DeviceName,
                s.Bounds.X,
                s.Bounds.Y,
                s.Bounds.Width,
                s.Bounds.Height,
                s.Primary));
        }
        return list;
    }

    public void CaptureSnapshotIfNeeded()
    {
        if (snapshot != null) return;
        string layoutFile = Path.Combine(livelyDataDir, "WallpaperLayout.json");
        string? layoutJson = File.Exists(layoutFile) ? File.ReadAllText(layoutFile) : null;
        snapshot = new WallpaperSnapshot
        {
            WindowsWallpaperPath = windowsWallpaper.GetCurrentWallpaperPath(),
            LivelyLayoutJson = layoutJson,
            WasLivelyRunning = IsRunning,
            CapturedUtc = DateTime.UtcNow
        };
    }

    public WallpaperSnapshot? CurrentSnapshot => snapshot;

    public async Task<bool> EnsureStartedAsync(CancellationToken ct = default)
    {
        if (!IsAvailable || ExecutablePath == null) return false;
        if (IsRunning) return true;

        if (!startProcess(ExecutablePath)) return false;
        for (int i = 0; i < 20; i++)
        {
            if (ct.IsCancellationRequested) return false;
            if (IsRunning)
            {
                await runner.RunAsync(ExecutablePath, "app --showApp false", ct).ConfigureAwait(false);
                return true;
            }
            await Task.Delay(250, ct).ConfigureAwait(false);
        }
        return IsRunning;
    }

    public async Task<bool> ApplyAsync(
        string sourcePath,
        int monitorIndex = -1,
        WallpaperLayoutMode layout = WallpaperLayoutMode.PerMonitor,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(sourcePath)) return false;
        if (!File.Exists(sourcePath) && !Directory.Exists(sourcePath)) return false;
        if (!await EnsureStartedAsync(ct).ConfigureAwait(false) || ExecutablePath == null) return false;

        CaptureSnapshotIfNeeded();

        string preparedPath = PrepareSourceForLively(sourcePath);
        string layoutArg = layout switch
        {
            WallpaperLayoutMode.Span => "span",
            WallpaperLayoutMode.Duplicate => "duplicate",
            _ => "per"
        };
        await runner.RunAsync(ExecutablePath, $"app --layout {layoutArg}", ct).ConfigureAwait(false);

        string monitorArg = monitorIndex > 0 ? $" --monitor {monitorIndex}" : "";
        var res = await runner.RunAsync(ExecutablePath, $"setwp --file \"{preparedPath}\"{monitorArg}", ct).ConfigureAwait(false);
        if (res.Success)
            IsPaused = false;
        return res.Success;
    }

    string PrepareSourceForLively(string sourcePath)
    {
        if (Directory.Exists(sourcePath) && File.Exists(Path.Combine(sourcePath, "LivelyInfo.json")))
            return Path.GetFullPath(sourcePath);

        if (File.Exists(sourcePath) && DetectMediaKind(sourcePath) == WallpaperMediaKind.HtmlCanvas)
        {
            string? parent = Path.GetDirectoryName(Path.GetFullPath(sourcePath));
            if (parent != null && File.Exists(Path.Combine(parent, "LivelyInfo.json")))
                return parent;

            string stageDir = Path.Combine(stagingRoot, SanitizeName(Path.GetFileNameWithoutExtension(sourcePath)));
            Directory.CreateDirectory(stageDir);
            string fileName = Path.GetFileName(sourcePath);
            File.Copy(sourcePath, Path.Combine(stageDir, fileName), true);
            WriteLivelyInfo(stageDir, Path.GetFileNameWithoutExtension(sourcePath), fileName, isWeb: true);
            return stageDir;
        }

        return Path.GetFullPath(sourcePath);
    }

    public async Task<bool> PauseAsync(CancellationToken ct = default)
    {
        if (!IsAvailable || ExecutablePath == null || !IsRunning) return false;
        var res = await runner.RunAsync(ExecutablePath, "app --play false", ct).ConfigureAwait(false);
        if (res.Success) IsPaused = true;
        return res.Success;
    }

    public async Task<bool> ResumeAsync(CancellationToken ct = default)
    {
        if (!IsAvailable || ExecutablePath == null || !IsRunning) return false;
        var res = await runner.RunAsync(ExecutablePath, "app --play true", ct).ConfigureAwait(false);
        if (res.Success) IsPaused = false;
        return res.Success;
    }

    public async Task<bool> SetVolumeAsync(int volume, CancellationToken ct = default)
    {
        if (!IsAvailable || ExecutablePath == null || !IsRunning) return false;
        int clamped = Math.Clamp(volume, 0, 100);
        var res = await runner.RunAsync(ExecutablePath, $"app --volume {clamped}", ct).ConfigureAwait(false);
        return res.Success;
    }

    public async Task<bool> CloseWallpaperAsync(int monitorIndex = -1, CancellationToken ct = default)
    {
        if (!IsAvailable || ExecutablePath == null || !IsRunning) return false;
        var res = await runner.RunAsync(ExecutablePath, $"closewp --monitor {monitorIndex}", ct).ConfigureAwait(false);
        return res.Success;
    }

    public async Task<bool> RestoreOriginalAsync(CancellationToken ct = default)
    {
        bool ok = true;
        if (IsAvailable && ExecutablePath != null && IsRunning)
        {
            await runner.RunAsync(ExecutablePath, "closewp --monitor -1", ct).ConfigureAwait(false);

            if (snapshot is { WasLivelyRunning: true, LivelyLayoutJson: not null })
            {
                try
                {
                    var items = JsonSerializer.Deserialize<List<LivelyLayoutEntry>>(snapshot.LivelyLayoutJson);
                    if (items != null)
                    {
                        foreach (var item in items)
                        {
                            if (string.IsNullOrWhiteSpace(item.LivelyInfoPath) || !File.Exists(item.LivelyInfoPath))
                                continue;
                            string dir = Path.GetDirectoryName(item.LivelyInfoPath) ?? item.LivelyInfoPath;
                            int mon = item.LivelyScreen?.Index ?? 1;
                            await runner.RunAsync(ExecutablePath, $"setwp --file \"{dir}\" --monitor {mon}", ct).ConfigureAwait(false);
                        }
                    }
                }
                catch { }
            }
            else if (snapshot is { WasLivelyRunning: false })
            {
                await runner.RunAsync(ExecutablePath, "app --shutdown true", ct).ConfigureAwait(false);
            }
        }

        if (!string.IsNullOrWhiteSpace(snapshot?.WindowsWallpaperPath) && File.Exists(snapshot.WindowsWallpaperPath))
        {
            ok &= windowsWallpaper.SetWallpaperPath(snapshot.WindowsWallpaperPath);
        }

        IsPaused = false;
        snapshot = null;
        return ok;
    }

    public async Task<string?> ImportCustomWallpaperAsync(string sourceFileOrDirectory, string libraryDirectory, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(sourceFileOrDirectory)) return null;
        if (!WallpaperMediaDetector.IsSupportedImportExtension(sourceFileOrDirectory)) return null;

        Directory.CreateDirectory(libraryDirectory);

        if (Directory.Exists(sourceFileOrDirectory))
        {
            string name = SanitizeName(new DirectoryInfo(sourceFileOrDirectory).Name);
            string destDir = Path.Combine(libraryDirectory, name);
            CopyDirectory(sourceFileOrDirectory, destDir);
            if (!File.Exists(Path.Combine(destDir, "LivelyInfo.json")) && File.Exists(Path.Combine(destDir, "index.html")))
                WriteLivelyInfo(destDir, name, "index.html", isWeb: true);
            return destDir;
        }

        if (!File.Exists(sourceFileOrDirectory)) return null;
        string fileName = Path.GetFileName(sourceFileOrDirectory);
        string safeBase = SanitizeName(Path.GetFileNameWithoutExtension(fileName));
        string targetDir = Path.Combine(libraryDirectory, safeBase);
        Directory.CreateDirectory(targetDir);
        string targetFile = Path.Combine(targetDir, fileName);
        await using (var src = File.OpenRead(sourceFileOrDirectory))
        await using (var dst = File.Create(targetFile))
        {
            await src.CopyToAsync(dst, ct).ConfigureAwait(false);
        }

        bool isWeb = DetectMediaKind(targetFile) == WallpaperMediaKind.HtmlCanvas;
        if (isWeb)
        {
            WriteLivelyInfo(targetDir, safeBase, fileName, isWeb: true);
            return targetDir;
        }
        return targetFile;
    }

    static void CopyDirectory(string sourceDir, string destDir)
    {
        Directory.CreateDirectory(destDir);
        foreach (string file in Directory.GetFiles(sourceDir))
            File.Copy(file, Path.Combine(destDir, Path.GetFileName(file)), true);
        foreach (string sub in Directory.GetDirectories(sourceDir))
            CopyDirectory(sub, Path.Combine(destDir, Path.GetFileName(sub)));
    }

    static void WriteLivelyInfo(string dir, string title, string fileName, bool isWeb)
    {
        var info = new
        {
            AppVersion = "2.2.1.0",
            Title = title,
            Desc = "Imported by TienLinhAI",
            Author = "TienLinhAI",
            License = "",
            Type = isWeb ? "web" : "video",
            FileName = fileName,
            Arguments = ""
        };
        string json = JsonSerializer.Serialize(info, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(Path.Combine(dir, "LivelyInfo.json"), json);
    }

    static string SanitizeName(string raw)
    {
        var invalid = Path.GetInvalidFileNameChars();
        string cleaned = new string(raw.Select(c => invalid.Contains(c) ? '_' : c).ToArray()).Trim();
        return string.IsNullOrWhiteSpace(cleaned) ? "custom-wallpaper" : cleaned;
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
    }

    sealed class LivelyLayoutEntry
    {
        public LivelyScreenInfo? LivelyScreen { get; set; }
        public string? LivelyInfoPath { get; set; }
    }

    sealed class LivelyScreenInfo
    {
        public int Index { get; set; } = 1;
    }
}
#endif
