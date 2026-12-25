using Xunit;

namespace TienLinh.Tests;

public sealed class SpellTimingTests
{
    [Theory]
    [InlineData(0, 0)]     // Dẫn lôi: raise hand
    [InlineData(700, 1)]   // Mây lôi hội tụ: palms together
    [InlineData(1300, 2)]  // Kết ấn: closed-eyes hand seal
    [InlineData(1800, 3)]  // Tụ điện: fierce charge orb before strike
    [InlineData(2050, 3)]  // Still charging right before 2060ms strike
    [InlineData(2060, 4)]  // Thiên lôi giáng thế: arms spread release at strikeAtMs
    [InlineData(2600, 4)]  // Peak lightning release
    [InlineData(3500, 5)]  // Lôi quang tan dần: aftermath
    [InlineData(4899, 5)]  // End of spell
    public void ZiXiao_Keyframes_AlignWithLightningStrikeAndPhases(double elapsedMs, int expectedFrame)
    {
        int frame = SpellKeyframeTiming.ResolveKeyframe("ZiXiao", elapsedMs, 4900);
        Assert.Equal(expectedFrame, frame);
    }

    [Fact]
    public void ZiXiao_IsMonotonicAcrossWholeDuration()
    {
        int prev = 0;
        for (int ms = 0; ms < 4900; ms += 25)
        {
            int cur = SpellKeyframeTiming.ResolveKeyframe("ZiXiao", ms, 4900);
            Assert.InRange(cur, prev, 5);
            prev = cur;
        }
        Assert.Equal(5, prev);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(2570, 3)]
    [InlineData(3500, 4)]
    [InlineData(5000, 5)]
    public void WanJian_Keyframes_PreserveExistingSchedule(double elapsedMs, int expectedFrame)
    {
        int frame = SpellKeyframeTiming.ResolveKeyframe("WanJian", elapsedMs, 5400);
        Assert.Equal(expectedFrame, frame);
    }
}
