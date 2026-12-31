namespace TienLinh;

public enum PerformanceProfile
{
    PowerSaver,
    Balanced,
    HighQuality,
    Showcase,
    Auto
}

public sealed record PerformanceBudget(
    PerformanceProfile EffectiveProfile,
    int FpsCap,
    int MaxParticles,
    int MaxTextureDimension,
    double ParticleDensityScale,
    bool ReduceMotion
);

public sealed class PerformanceManager
{
    public PerformanceProfile Profile { get; set; } = PerformanceProfile.Auto;
    public int PreferredFpsCap { get; set; } = 60;

    public static PerformanceProfile DetectHardwareProfile(int processorCount, long totalRamBytes)
    {
        double ramGb = totalRamBytes / (1024d * 1024d * 1024d);
        if (processorCount <= 4 || ramGb < 6.0)
            return PerformanceProfile.PowerSaver;
        if (processorCount >= 8 && ramGb >= 14.0)
            return PerformanceProfile.HighQuality;
        return PerformanceProfile.Balanced;
    }

    public PerformanceBudget ResolveBudget()
    {
        var effective = Profile == PerformanceProfile.Auto
            ? DetectHardwareProfile(Environment.ProcessorCount, GC.GetGCMemoryInfo().TotalAvailableMemoryBytes)
            : Profile;

        int fps = PreferredFpsCap is 15 or 24 or 30 or 60 ? PreferredFpsCap : 60;

        return effective switch
        {
            PerformanceProfile.PowerSaver => new(effective, Math.Min(fps, 15), 18, 1920, 0.45, true),
            PerformanceProfile.Balanced => new(effective, fps, 36, 2560, 0.85, false),
            PerformanceProfile.HighQuality => new(effective, fps, 60, 3840, 1.0, false),
            PerformanceProfile.Showcase => new(effective, 60, 96, 3840, 1.35, false),
            _ => new(PerformanceProfile.Balanced, 60, 36, 2560, 0.85, false)
        };
    }

    public double ResolveMinFrameDelayMs(bool isMoving, bool isCasting, bool isHiddenOrPaused)
    {
        var budget = ResolveBudget();
        if (isHiddenOrPaused) return 500;
        // Spell overlays share the render budget with the animated wallpaper.
        // A paced 30 fps cast retains every projectile and avoids bursty 60 fps work.
        int targetFps = isCasting ? Math.Min(budget.FpsCap,30) :
            isMoving ? budget.FpsCap : Math.Min(budget.FpsCap,24);
        return 1000d / Math.Clamp(targetFps, 10, 60);
    }
}
