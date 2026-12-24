using System.Drawing;

namespace TienLinh;

public enum AppKind
{
    Unknown,
    Document,
    Spreadsheet,
    Presentation,
    Browser,
    Explorer,
    Other
}

public enum InteractionLevel
{
    Quiet,
    Normal,
    Lively
}

public sealed class WindowInteractionOptions
{
    public bool Enabled { get; set; } = true;
    public InteractionLevel Level { get; set; } = InteractionLevel.Normal;
    public bool AutoHideFullscreen { get; set; } = true;
    public bool AutoDialogue { get; set; } = true;
    public bool ClickThroughWhileWorking { get; set; } = true;
}

public readonly record struct SafeSpot(double X, double Y, bool IsEdgePerch, bool LookLeft, bool IsTopEdge = false);

public static class WindowCompanion
{
    public const int StabilityDelayMs = 2300;
    public const int DialogueCooldownMs = 110000;

    public static int CooldownMs(InteractionLevel level) => level switch
    {
        InteractionLevel.Quiet => 45000,
        InteractionLevel.Lively => 8000,
        _ => 18000
    };

    public static AppKind ClassifyProcess(string? processName)
    {
        if (string.IsNullOrWhiteSpace(processName)) return AppKind.Unknown;
        return processName.Trim().ToLowerInvariant() switch
        {
            "winword" or "acrobat" or "acrord32" or "foxitpdfreader" or "foxitreader" or "sumatrapdf" or "wps" => AppKind.Document,
            "excel" or "et" => AppKind.Spreadsheet,
            "powerpnt" or "wpp" => AppKind.Presentation,
            "chrome" or "msedge" or "firefox" or "brave" or "opera" or "coccoc" => AppKind.Browser,
            "explorer" => AppKind.Explorer,
            _ => AppKind.Other
        };
    }

    /// <summary>
    /// Computes a safe resting/perching coordinate that avoids title-bar caption buttons,
    /// browser tabs/address bar, and screen edges across multi-monitor/DPI setups.
    /// </summary>
    public static SafeSpot? ComputeSafeSpot(
        Rectangle window,
        Rectangle work,
        double width,
        double height,
        AppKind kind,
        bool isMaximized,
        double preferSideFraction = 0)
    {
        if (work.Width < width || work.Height < height) return null;

        // Maximized or nearly fullscreen windows: rest in a safe bottom corner inside work area.
        bool coversMost = isMaximized ||
            (window.Width >= work.Width * 0.88 && window.Height >= work.Height * 0.88);
        if (window.IsEmpty || coversMost)
        {
            bool leftCorner = preferSideFraction < 0.5;
            double cx = leftCorner ? work.Left + 12 : work.Right - width - 12;
            double cy = work.Bottom - height - 6;
            return new SafeSpot(
                Math.Clamp(cx, work.Left, work.Right - width),
                Math.Clamp(cy, work.Top, work.Bottom - height),
                IsEdgePerch: false,
                LookLeft: !leftCorner);
        }

        // Explorer: prefer horizontal top edge (avoiding top-right caption buttons) so PeekWindow rests hands on the edge.
        if (kind == AppKind.Explorer)
        {
            int capReserve = (int)Math.Min(210, Math.Max(95, window.Width * 0.28));
            double topEnd = Math.Min(window.Right - capReserve, work.Right) - width;
            double topStart = Math.Max(window.Left + 12, work.Left);
            if (window.Top >= work.Top + height * 0.88 &&
                window.Top < work.Bottom - height * 0.13 &&
                topEnd >= topStart)
            {
                double px = topStart + (topEnd - topStart) * Math.Clamp(preferSideFraction, 0, 1);
                return new SafeSpot(
                    Math.Clamp(px, work.Left, work.Right - width),
                    Math.Clamp(window.Top - height * (736.0 / 840.0), work.Top, work.Bottom - height),
                    IsEdgePerch: true,
                    LookLeft: px > window.Left + window.Width * 0.5,
                    IsTopEdge: true);
            }
        }

        // Browsers have tabs + address bar at top; Explorer fallback if no top edge room.
        // Prefer side/bottom-corner beside the window so we never block tabs, URL bar, or close buttons.
        if (kind is AppKind.Browser or AppKind.Explorer)
        {
            // Try right side of window first, then left side, then safe bottom corner.
            double rightRoom = work.Right - window.Right;
            double leftRoom = window.Left - work.Left;
            if (rightRoom >= width * 0.85)
            {
                double sx = Math.Clamp(window.Right - width * 0.12, work.Left, work.Right - width);
                double sy = Math.Clamp(kind == AppKind.Explorer ? window.Top + 48 : window.Bottom - height, work.Top, work.Bottom - height);
                return new SafeSpot(sx, sy, IsEdgePerch: true, LookLeft: true);
            }
            if (leftRoom >= width * 0.85)
            {
                double sx = Math.Clamp(window.Left - width * 0.88, work.Left, work.Right - width);
                double sy = Math.Clamp(kind == AppKind.Explorer ? window.Top + 48 : window.Bottom - height, work.Top, work.Bottom - height);
                return new SafeSpot(sx, sy, IsEdgePerch: true, LookLeft: false);
            }
            double fx = preferSideFraction < 0.5 ? work.Left + 12 : work.Right - width - 12;
            double fy = work.Bottom - height - 6;
            return new SafeSpot(
                Math.Clamp(fx, work.Left, work.Right - width),
                Math.Clamp(fy, work.Top, work.Bottom - height),
                IsEdgePerch: false,
                LookLeft: preferSideFraction >= 0.5);
        }

        // For Document / Spreadsheet / Presentation / Other:
        // Avoid top-right caption buttons (proportional up to 210px on wide windows).
        int captionReserve = (int)Math.Min(210, Math.Max(95, window.Width * 0.28));
        double safeTopEnd = Math.Min(window.Right - captionReserve, work.Right) - width;
        double safeTopStart = Math.Max(window.Left, work.Left);
        if (window.Top >= work.Top + height * 0.87 &&
            window.Top < work.Bottom - height * 0.13 &&
            safeTopEnd >= safeTopStart)
        {
            double px = safeTopStart + (safeTopEnd - safeTopStart) * Math.Clamp(preferSideFraction, 0, 1);
            return new SafeSpot(
                Math.Clamp(px, work.Left, work.Right - width),
                Math.Clamp(window.Top - height * 0.87, work.Top, work.Bottom - height),
                IsEdgePerch: true,
                LookLeft: px > window.Left + window.Width * 0.5,
                IsTopEdge: true);
        }

        // Fallback to left/right edge beside the window.
        if (work.Right - window.Right >= width * 0.85)
        {
            return new SafeSpot(
                Math.Clamp(window.Right - width * 0.12, work.Left, work.Right - width),
                Math.Clamp(window.Bottom - height, work.Top, work.Bottom - height),
                IsEdgePerch: true,
                LookLeft: true);
        }
        if (window.Left - work.Left >= width * 0.85)
        {
            return new SafeSpot(
                Math.Clamp(window.Left - width * 0.88, work.Left, work.Right - width),
                Math.Clamp(window.Bottom - height, work.Top, work.Bottom - height),
                IsEdgePerch: true,
                LookLeft: false);
        }

        // Final safe fallback: desktop bottom corner.
        bool useLeft = window.Left + window.Width * 0.5 > work.Left + work.Width * 0.5;
        return new SafeSpot(
            Math.Clamp(useLeft ? work.Left + 12 : work.Right - width - 12, work.Left, work.Right - width),
            Math.Clamp(work.Bottom - height - 6, work.Top, work.Bottom - height),
            IsEdgePerch: false,
            LookLeft: !useLeft);
    }

    public static string? PickDialogue(AppKind kind, int roll) =>
        "Đạo hữu đang làm việc à? Cố lên nhé! ♡";
}
