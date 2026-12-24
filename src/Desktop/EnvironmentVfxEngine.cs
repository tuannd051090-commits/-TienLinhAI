namespace TienLinh;

public sealed record EnvironmentVfxState(
    string EffectKind,
    double NormalizedX,
    double NormalizedY,
    double RangeH,
    int SwordCount,
    string AccentColor,
    double Intensity,
    bool IsBreakthrough,
    long StartedMs
);

public sealed class EnvironmentVfxEngine : IDisposable
{
    readonly IDisposable subSpell;
    readonly IDisposable subBreakthrough;
    readonly IDisposable subScene;

    public EnvironmentVfxState Current { get; private set; } = IdleState;

    static readonly EnvironmentVfxState IdleState = new("None", 0.5, 0.75, 1.0, 0, "#b894ff", 0.0, false, 0);

    public EnvironmentVfxEngine(SceneEventBus bus)
    {
        subSpell = bus.Subscribe<SpellCastEvent>(OnSpellCast);
        subBreakthrough = bus.Subscribe<BreakthroughEvent>(OnBreakthrough);
        subScene = bus.Subscribe<SceneChangedEvent>(_ => Reset());
    }

    void OnSpellCast(SpellCastEvent e)
    {
        string kind = e.SpellId switch
        {
            "WanJian" => "SwordArray",
            "ZiXiao" => "ThunderTribulation",
            "FaXiang" => "FaXiangHalo",
            "IceLotus" => "IceLotus",
            "PurpleLotus" => "PurpleLotus",
            _ => "SpiritAura"
        };
        string color = e.SpellId switch
        {
            "WanJian" => "#9ce8ff",
            "ZiXiao" => "#c484ff",
            "FaXiang" => "#ffd87a",
            "IceLotus" => "#a8f0ff",
            "PurpleLotus" => "#d69cff",
            _ => "#b894ff"
        };
        Current = new EnvironmentVfxState(
            kind,
            e.NormalizedX,
            e.NormalizedY,
            Math.Clamp(e.RangeH, 0.5, 5.0),
            e.SpellId == "WanJian" ? 16 : 0,
            color,
            1.0,
            false,
            e.TimestampMs);
    }

    void OnBreakthrough(BreakthroughEvent e)
    {
        Current = new EnvironmentVfxState(
            "BreakthroughTribulation",
            0.5,
            0.72,
            3.2,
            0,
            "#f3d792",
            1.0,
            true,
            e.TimestampMs);
    }

    public void Reset() => Current = IdleState;

    public void Dispose()
    {
        subSpell.Dispose();
        subBreakthrough.Dispose();
        subScene.Dispose();
    }
}
