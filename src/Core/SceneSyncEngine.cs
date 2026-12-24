namespace TienLinh;

public sealed record CharacterSyncState(
    long TimestampMs,
    string Pose,
    double ScreenX,
    double ScreenY,
    double NormalizedX,
    double NormalizedY,
    double VelocityX,
    double VelocityY,
    double AccelerationX,
    double AccelerationY,
    bool FacingLeft,
    int MonitorIndex,
    int ScreenWidth,
    int ScreenHeight,
    int RealmIndex,
    int RealmLevel,
    double BreakthroughProximity,
    string? ActiveSpell,
    long SpellStartMs,
    double SpellRangeH,
    string AuraColor,
    double AuraIntensity,
    bool Paused
);

public sealed class SceneSyncEngine
{
    readonly SceneEventBus eventBus;
    long lastTimestampMs;
    double prevVx, prevVy;
    string lastPose = "";
    string? lastSpell;

    public CharacterSyncState? Latest { get; private set; }

    public SceneSyncEngine(SceneEventBus eventBus)
    {
        this.eventBus = eventBus;
    }

    public CharacterSyncState Update(
        long monotonicMs,
        string pose,
        double screenX,
        double screenY,
        double normalizedX,
        double normalizedY,
        double velocityX,
        double velocityY,
        bool facingLeft,
        int monitorIndex,
        int screenWidth,
        int screenHeight,
        long totalCultivationMs,
        string? activeSpell,
        long spellStartMs,
        double spellRangeH,
        bool paused)
    {
        double dtSec = lastTimestampMs > 0
            ? Math.Max(0.016, (monotonicMs - lastTimestampMs) / 1000d)
            : 0.033;
        lastTimestampMs = monotonicMs;

        double ax = (velocityX - prevVx) / dtSec;
        double ay = (velocityY - prevVy) / dtSec;
        prevVx = velocityX;
        prevVy = velocityY;

        var stage = Stage.At(totalCultivationMs);
        double proximity = 0;
        if (stage.Goal > 0)
        {
            long start = Stage.All[stage.Index].Hours * 3600000L;
            proximity = Math.Clamp((double)(totalCultivationMs - start) / Math.Max(1, stage.Goal - start), 0, 1);
        }

        string auraColor = ResolveAuraColor(stage.Index, activeSpell);
        double baseIntensity = pose == "Meditation" ? 0.55 + proximity * 0.45 : 0.35 + proximity * 0.25;
        double auraIntensity = !string.IsNullOrEmpty(activeSpell) ? 1.0 : Math.Clamp(baseIntensity, 0.2, 1.0);

        var state = new CharacterSyncState(
            monotonicMs,
            pose,
            screenX,
            screenY,
            normalizedX,
            normalizedY,
            velocityX,
            velocityY,
            ax,
            ay,
            facingLeft,
            monitorIndex,
            screenWidth,
            screenHeight,
            stage.Index,
            stage.Level,
            proximity,
            activeSpell,
            spellStartMs,
            spellRangeH,
            auraColor,
            auraIntensity,
            paused);

        Latest = state;

        if (!string.Equals(lastPose, pose, StringComparison.Ordinal))
        {
            lastPose = pose;
            eventBus.Publish(new CharacterActionEvent(pose, normalizedX, normalizedY, monotonicMs));
        }

        if (!string.Equals(lastSpell, activeSpell, StringComparison.Ordinal))
        {
            lastSpell = activeSpell;
            if (!string.IsNullOrEmpty(activeSpell))
                eventBus.Publish(new SpellCastEvent(activeSpell, normalizedX, normalizedY, spellRangeH, monotonicMs));
        }

        return state;
    }

    public static WallpaperSyncPacket ToPacket(CharacterSyncState state) =>
        new(
            state.TimestampMs,
            state.Pose,
            state.ScreenX,
            state.ScreenY,
            state.VelocityX,
            state.VelocityY,
            state.AccelerationX,
            state.AccelerationY,
            state.MonitorIndex,
            state.ScreenWidth,
            state.ScreenHeight,
            state.RealmIndex,
            state.RealmLevel,
            state.ActiveSpell,
            state.SpellStartMs,
            state.SpellRangeH,
            state.AuraColor,
            state.AuraIntensity,
            state.Paused);

    static string ResolveAuraColor(int realmIndex, string? activeSpell)
    {
        if (!string.IsNullOrEmpty(activeSpell))
        {
            return activeSpell switch
            {
                "WanJian" => "#9ce8ff",
                "ZiXiao" => "#c484ff",
                "FaXiang" => "#ffd87a",
                _ => "#d4b2ff"
            };
        }
        return realmIndex >= 4 ? "#f3d792" : "#b894ff";
    }
}
