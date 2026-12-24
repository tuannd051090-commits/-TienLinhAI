using Xunit;

namespace TienLinh.Tests;

public sealed class ComboStudioIntegrationTests
{
    [Fact]
    public void TimelineSlots_ComputesCumulativeStartAndEnd()
    {
        var seq = new ComboSequence
        {
            Name = "Test",
            Steps =
            [
                new ComboStep { ActionId = "CastHandSeal", DurationMs = 2000, Speed = 1.0 },
                new ComboStep { ActionId = "WanJian", DurationMs = 6000, Speed = 2.0, EnvironmentEffect = "Petals" }
            ]
        };

        var slots = ComboStudioIntegration.ComputeTimelineSlots(seq);
        Assert.Equal(2, slots.Count);
        Assert.Equal(0, slots[0].StartMs);
        Assert.Equal(2000, slots[0].EndMs);
        Assert.Equal(2000, slots[1].StartMs);
        Assert.Equal(5000, slots[1].EndMs);
        Assert.Equal("Petals", slots[1].EnvironmentEffect);
    }

    [Fact]
    public void ImportExport_SanitizesAndRejectsUnsafePayloads()
    {
        var seq = new ComboSequence
        {
            Name = "Vạn Kiếm Combo",
            TriggerMode = ComboTriggerMode.OnIdle,
            Steps = [ActionRegistry.CreateDefaultStep("CastHandSeal"), ActionRegistry.CreateDefaultStep("WanJian")]
        };

        string json = ComboStudioIntegration.ExportJson(seq);
        Assert.True(ComboStudioIntegration.TryImportJson(json, out var imported, out var err), err);
        Assert.NotNull(imported);
        Assert.Equal("Vạn Kiếm Combo", imported!.Name);
        Assert.Equal(2, imported.Steps.Count);

        Assert.False(ComboStudioIntegration.TryImportJson("{\"name\":\"<script>alert(1)</script>\",\"steps\":[{\"actionId\":\"Idle\"}]}", out _, out _));
        Assert.False(ComboStudioIntegration.TryImportJson("{\"name\":\"bad\",\"steps\":[{\"actionId\":\"UnknownHack\"}]}", out _, out _));
    }

    [Fact]
    public void AutoTriggers_EvaluatesModesCorrectly()
    {
        var idleSeq = new ComboSequence
        {
            Name = "Idle",
            Enabled = true,
            TriggerMode = ComboTriggerMode.OnIdle,
            LastTriggeredMs = 0,
            Steps = [ActionRegistry.CreateDefaultStep("Meditation")]
        };
        var taskSeq = new ComboSequence
        {
            Name = "Task",
            Enabled = true,
            TriggerMode = ComboTriggerMode.OnTaskCompleted,
            Steps = [ActionRegistry.CreateDefaultStep("Happy")]
        };

        var idleHit = ComboStudioIntegration.EvaluateAutoTriggers(
            [idleSeq],
            new ComboTriggerContext(DateTime.Now, 200_000, true, false, false, 50));
        Assert.Same(idleSeq, idleHit);

        var taskHit = ComboStudioIntegration.EvaluateAutoTriggers(
            [taskSeq],
            new ComboTriggerContext(DateTime.Now, 1000, false, true, false, 50));
        Assert.Same(taskSeq, taskHit);
    }

    [Fact]
    public void EnvironmentVfxEngine_ReactsAndResetsCleanly()
    {
        var bus = new SceneEventBus();
        using var vfx = new EnvironmentVfxEngine(bus);

        Assert.Equal("None", vfx.Current.EffectKind);

        bus.Publish(new SpellCastEvent("WanJian", 0.5, 0.75, 3.0, 1000));
        Assert.Equal("SwordArray", vfx.Current.EffectKind);
        Assert.Equal(16, vfx.Current.SwordCount);

        bus.Publish(new BreakthroughEvent(4, "Hóa Thần", 2000));
        Assert.Equal("BreakthroughTribulation", vfx.Current.EffectKind);
        Assert.True(vfx.Current.IsBreakthrough);

        bus.Publish(new SceneChangedEvent("thanh-van-tien-dao", "Thanh Vân Tiên Đảo", 3000));
        Assert.Equal("None", vfx.Current.EffectKind);
        Assert.False(vfx.Current.IsBreakthrough);
    }
}
