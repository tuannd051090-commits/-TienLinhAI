using System.Windows;
using Xunit;
using TienLinh;

public class ActionConceptTests
{
    [Fact]
    public void SpritePackPreserves23OldAndAdds5NewConceptPoses()
    {
        var pack = SpritePack.Load(Assets.Shared.Root);
        Assert.True(pack.Count >= 28);

        var expected = new (Pose Pose, int Frames)[]
        {
            (Pose.RunBell, 6),
            (Pose.ReadCalendar, 4),
            (Pose.WriteNotes, 4),
            (Pose.CastHandSeal, 6),
            (Pose.SummonSword, 6)
        };

        foreach (var (pose, count) in expected)
        {
            var clip = pack.Resolve(pose, 0, 0);
            Assert.Equal(count, clip.Frames.Length);
            Assert.False(clip.FacesLeft);
            foreach (var f in clip.Frames)
            {
                Assert.Equal(720, f.Width);
                Assert.Equal(840, f.Height);
                Assert.Equal(360, f.AnchorX);
                Assert.Equal(736, f.AnchorY);
            }
        }
    }

    [Fact]
    public void ActionRegistryRegistersAllNewActionsAndNormalizesSteps()
    {
        foreach (var id in new[] { "RunBell", "ReadCalendar", "WriteNotes", "CastHandSeal", "SummonSword" })
        {
            var def = ActionRegistry.Find(id);
            Assert.NotNull(def);
            Assert.Equal(ActionCategory.Concept, def!.Category);
        }

        var raw = new ComboStep { ActionId = "SummonSword", DurationMs = 999999, Speed = 10, RangeH = 99 };
        var norm = ActionRegistry.Normalize(raw);
        Assert.Equal(10000, norm.DurationMs);
        Assert.Equal(3.0, norm.Speed);
        Assert.Equal(5.0, norm.RangeH);
    }

    [Fact]
    public void ComboScheduleHelperMatchesDueMinuteOncePerDay()
    {
        var seq = new ComboSequence
        {
            Name = "Morning",
            AutoScheduleHHmm = "08:30",
            Enabled = true,
            Steps = [ActionRegistry.CreateDefaultStep("CastHandSeal")]
        };
        var due = new DateTime(2026, 12, 23, 8, 30, 0);
        Assert.True(ActionRegistry.IsDueSchedule(seq, due));
        seq.LastRunYmd = "2026-12-23";
        Assert.False(ActionRegistry.IsDueSchedule(seq, due));
    }
}
