using Xunit;

namespace TienLinh.Tests;

public sealed class SpellTimingTests
{
    [Theory]
    [InlineData("WanJian",SpellKeyframeTiming.SwordDurationMs,2570,4)]
    [InlineData("ZiXiao",SpellKeyframeTiming.ThunderDurationMs,2060,5)]
    [InlineData("FaXiang",7400,2850,3)]
    [InlineData("BingJing",5400,1840,5,.34)]
    [InlineData("LiuHuo",SpellKeyframeTiming.FireDurationMs,840,5)]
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
        Assert.Equal(4170d,SpellKeyframeTiming.FireLaunchMs(1,6)+1080);
        Assert.Equal(5970d,SpellKeyframeTiming.FireLaunchMs(2,6)+1080);
        for(int wave=0;wave<SpellKeyframeTiming.AttackWaveCount;wave++){
            Assert.Equal(SpellKeyframeTiming.FireImpactMs(wave),SpellKeyframeTiming.FireLaunchMs(wave,0)+1080);
            if(wave<SpellKeyframeTiming.AttackWaveCount-1)
                Assert.True(SpellKeyframeTiming.FireLaunchMs(wave,6)+1080<SpellKeyframeTiming.FireLaunchMs(wave+1,0));
        }
    }

    [Fact]
    public void ZiXiao_IsMonotonicAcrossWholeDuration()
    {
        int prev = 0;
        for (int ms = 0; ms < SpellKeyframeTiming.ThunderDurationMs; ms += 25)
        {
            int cur = SpellKeyframeTiming.ResolveKeyframe("ZiXiao", ms, SpellKeyframeTiming.ThunderDurationMs);
            Assert.InRange(cur, prev, 5);
            prev = cur;
        }
        Assert.Equal(5, prev);
    }

    [Fact]
    public void ThreeDistinctReleasesKeepGestureAtEachWave(){
        Assert.Equal(3,SpellKeyframeTiming.AttackWaveCount);
        for(int wave=0;wave<SpellKeyframeTiming.AttackWaveCount;wave++){
            int sword=SpellKeyframeTiming.SwordWaveMs(wave),thunder=SpellKeyframeTiming.ThunderStrikeMs(wave),fire=SpellKeyframeTiming.FireWaveMs(wave);
            Assert.Equal(4,SpellKeyframeTiming.Sample("WanJian",sword,SpellKeyframeTiming.SwordDurationMs).Frame);
            Assert.Equal(5,SpellKeyframeTiming.Sample("ZiXiao",thunder,SpellKeyframeTiming.ThunderDurationMs).Frame);
            Assert.Equal(5,SpellKeyframeTiming.Sample("LiuHuo",fire,SpellKeyframeTiming.FireDurationMs).Frame);
            Assert.True(SpellKeyframeTiming.Sample("WanJian",sword,SpellKeyframeTiming.SwordDurationMs).Pulse>.75);
            Assert.True(SpellKeyframeTiming.Sample("ZiXiao",thunder,SpellKeyframeTiming.ThunderDurationMs).Pulse>.75);
            Assert.True(SpellKeyframeTiming.Sample("LiuHuo",fire,SpellKeyframeTiming.FireDurationMs).Pulse>.75);
        }
        Assert.True(SpellKeyframeTiming.SwordWaveMs(2)+12*40+840<SpellKeyframeTiming.SwordDurationMs);
        Assert.True(SpellKeyframeTiming.ThunderStrikeMs(2)+1060<SpellKeyframeTiming.ThunderDurationMs);
        Assert.True(SpellKeyframeTiming.FireLaunchMs(2,6)+1080+720<SpellKeyframeTiming.FireDurationMs);
    }

    [Fact]
    public void FireGestureChargesAndReleasesOncePerVolley(){
        for(int wave=0;wave<SpellKeyframeTiming.AttackWaveCount;wave++){
            int fire=SpellKeyframeTiming.FireWaveMs(wave);
            Assert.Equal(4,SpellKeyframeTiming.Sample("LiuHuo",fire-1,SpellKeyframeTiming.FireDurationMs).Frame);
            Assert.Equal(0,SpellKeyframeTiming.Sample("LiuHuo",fire-1,SpellKeyframeTiming.FireDurationMs).Pulse);
            Assert.Equal(5,SpellKeyframeTiming.Sample("LiuHuo",fire,SpellKeyframeTiming.FireDurationMs).Frame);
            Assert.Equal(1,SpellKeyframeTiming.Sample("LiuHuo",fire,SpellKeyframeTiming.FireDurationMs).Pulse);
            Assert.Equal(5,SpellKeyframeTiming.Sample("LiuHuo",SpellKeyframeTiming.FireLaunchMs(wave,6),SpellKeyframeTiming.FireDurationMs).Frame);
            Assert.Equal(0,SpellKeyframeTiming.Sample("LiuHuo",fire+660,SpellKeyframeTiming.FireDurationMs).Pulse);
        }
    }

    [Fact]
    public void FireUsesOneHandSealAndThreeHandThrusts()
    {
        int releases=0,previous=-1;
        for(int ms=0;ms<SpellKeyframeTiming.FireDurationMs;ms++){
            var beat=SpellKeyframeTiming.Sample("LiuHuo",ms,SpellKeyframeTiming.FireDurationMs);
            if(beat.Frame==5&&previous!=5)releases++;
            if(ms>=SpellKeyframeTiming.FireFirstLaunchMs){
                Assert.DoesNotContain(beat.Frame,new[]{1,2,3});
                Assert.Equal(0d,beat.Charge);
            }
            previous=beat.Frame;
        }
        Assert.Equal(3,releases);
        for(int wave=1;wave<SpellKeyframeTiming.AttackWaveCount;wave++){
            int launch=SpellKeyframeTiming.FireWaveMs(wave);
            Assert.Equal(4,SpellKeyframeTiming.Sample("LiuHuo",launch-400,SpellKeyframeTiming.FireDurationMs).Frame);
            Assert.Equal(4,SpellKeyframeTiming.Sample("LiuHuo",launch-1,SpellKeyframeTiming.FireDurationMs).Frame);
            Assert.Equal(5,SpellKeyframeTiming.Sample("LiuHuo",launch,SpellKeyframeTiming.FireDurationMs).Frame);
        }
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(2570, 4)]
    [InlineData(3500, 4)]
    [InlineData(5000, 4)]
    [InlineData(7100, 5)]
    public void WanJian_Keyframes_PreserveExistingSchedule(double elapsedMs, int expectedFrame)
    {
        int frame = SpellKeyframeTiming.ResolveKeyframe("WanJian", elapsedMs, SpellKeyframeTiming.SwordDurationMs);
        Assert.Equal(expectedFrame, frame);
    }
}
