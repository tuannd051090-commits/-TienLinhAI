using Xunit;

namespace TienLinh.Tests;

public sealed class SpellTimingTests
{
    [Theory]
    [InlineData("WanJian",5400,2570,4)]
    [InlineData("ZiXiao",4900,2060,5)]
    [InlineData("FaXiang",7400,2850,3)]
    [InlineData("BingJing",4600,1840,5,.34)]
    [InlineData("LiuHuo",4800,1920,5)]
    [InlineData("JinZhong",5200,2130,5,.36)]
    [InlineData("BeiDou",4900,2380,5,.39)]
    [InlineData("LianHua",5500,2250,5,.36)]
    public void ReleaseMatchesGesture(string id,int duration,int release,int frame,double peak=0){
        var beat=SpellKeyframeTiming.Sample(id,release,duration);
        Assert.Equal(frame,beat.Frame);
        Assert.Equal(1d,beat.Strength,6);
        Assert.True(beat.Pulse>.75);
        if(id=="FaXiang")Assert.Equal(1d,beat.Meditation);
        else Assert.Equal(frame-1,SpellKeyframeTiming.Sample(id,release-1,duration).Frame);
        if(peak>0)Assert.Equal(peak,beat.Phase,6);
        var end=SpellKeyframeTiming.Sample(id,duration,duration);
        Assert.Equal(1d,end.Phase,6);
        Assert.Equal(id is "WanJian" or "LiuHuo"?0d:1d,end.Return,6);
    }

    [Fact]
    public void MeteorWavesFitCast(){
        Assert.Equal(1920d,SpellKeyframeTiming.FireLaunchMs(0,0)+1080);
        Assert.Equal(4296d,SpellKeyframeTiming.FireLaunchMs(1,6)+1080);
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
    [InlineData(2570, 4)]
    [InlineData(3500, 4)]
    [InlineData(5000, 5)]
    public void WanJian_Keyframes_PreserveExistingSchedule(double elapsedMs, int expectedFrame)
    {
        int frame = SpellKeyframeTiming.ResolveKeyframe("WanJian", elapsedMs, 5400);
        Assert.Equal(expectedFrame, frame);
    }
}
