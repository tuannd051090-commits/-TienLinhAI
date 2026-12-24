using System.Text.Json.Serialization;

namespace TienLinh;

public enum WallpaperMediaKind
{
    Unknown,
    Mp4,
    WebM,
    Gif,
    HtmlCanvas,
    Image
}

public enum WallpaperLayoutMode
{
    PerMonitor,
    Span,
    Duplicate
}

public enum WallpaperScaleMode
{
    Fill,
    Fit,
    Stretch,
    Center
}

public sealed record WallpaperDisplayInfo(
    int Index,
    string DeviceName,
    int X,
    int Y,
    int Width,
    int Height,
    bool IsPrimary
);

public sealed class WallpaperSettings
{
    public bool Enabled { get; set; } = true;
    public bool AutoStartWithApp { get; set; } = true;
    public bool PauseOnFullscreen { get; set; } = true;
    public bool PauseWhenDesktopHidden { get; set; } = true;
    public bool RestoreOriginalOnDisable { get; set; } = true;
    public WallpaperLayoutMode Layout { get; set; } = WallpaperLayoutMode.PerMonitor;
    public WallpaperScaleMode ScaleMode { get; set; } = WallpaperScaleMode.Fill;
    public int Volume { get; set; }
    public int TargetMonitorIndex { get; set; } = -1;
    public string ActiveSceneId { get; set; } = "thanh-van-tien-dao";
    public string ActiveSourcePath { get; set; } = "";
    public List<string> CustomWallpapers { get; set; } = [];
    public PerformanceProfile Performance { get; set; } = PerformanceProfile.Auto;
    public int FpsCap { get; set; } = 30;
}

public sealed class WallpaperSnapshot
{
    public string? WindowsWallpaperPath { get; set; }
    public string? LivelyLayoutJson { get; set; }
    public bool WasLivelyRunning { get; set; }
    public DateTime CapturedUtc { get; set; } = DateTime.UtcNow;
}

public sealed record WallpaperCommandResult(bool Success, int ExitCode, string Message);

public interface IWallpaperCommandRunner
{
    Task<WallpaperCommandResult> RunAsync(string executablePath, string arguments, CancellationToken ct = default);
}

public interface IWindowsWallpaperService
{
    string? GetCurrentWallpaperPath();
    bool SetWallpaperPath(string? path);
}

public interface IWallpaperEngine : IDisposable
{
    string EngineName { get; }
    string? ExecutablePath { get; }
    bool IsAvailable { get; }
    bool IsRunning { get; }
    bool IsPaused { get; }
    string? UnavailableReason { get; }

    WallpaperMediaKind DetectMediaKind(string? path);
    IReadOnlyList<WallpaperDisplayInfo> GetDisplays();

    Task<bool> EnsureStartedAsync(CancellationToken ct = default);
    Task<bool> ApplyAsync(
        string sourcePath,
        int monitorIndex = -1,
        WallpaperLayoutMode layout = WallpaperLayoutMode.PerMonitor,
        CancellationToken ct = default);
    Task<bool> PauseAsync(CancellationToken ct = default);
    Task<bool> ResumeAsync(CancellationToken ct = default);
    Task<bool> SetVolumeAsync(int volume, CancellationToken ct = default);
    Task<bool> CloseWallpaperAsync(int monitorIndex = -1, CancellationToken ct = default);
    Task<bool> RestoreOriginalAsync(CancellationToken ct = default);
    Task<string?> ImportCustomWallpaperAsync(string sourceFileOrDirectory, string libraryDirectory, CancellationToken ct = default);
}

public static class WallpaperMediaDetector
{
    public static WallpaperMediaKind Detect(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return WallpaperMediaKind.Unknown;

        if (Directory.Exists(path))
        {
            if (File.Exists(Path.Combine(path, "index.html")) ||
                File.Exists(Path.Combine(path, "LivelyInfo.json")))
                return WallpaperMediaKind.HtmlCanvas;
            return WallpaperMediaKind.Unknown;
        }

        string ext = Path.GetExtension(path).ToLowerInvariant();
        return ext switch
        {
            ".mp4" or ".m4v" or ".mov" => WallpaperMediaKind.Mp4,
            ".webm" => WallpaperMediaKind.WebM,
            ".gif" => WallpaperMediaKind.Gif,
            ".html" or ".htm" => WallpaperMediaKind.HtmlCanvas,
            ".png" or ".jpg" or ".jpeg" or ".bmp" or ".webp" => WallpaperMediaKind.Image,
            _ => WallpaperMediaKind.Unknown
        };
    }

    public static bool IsSupportedImportExtension(string? path) =>
        Detect(path) is WallpaperMediaKind.Mp4
            or WallpaperMediaKind.WebM
            or WallpaperMediaKind.Gif
            or WallpaperMediaKind.HtmlCanvas
            or WallpaperMediaKind.Image;
}
