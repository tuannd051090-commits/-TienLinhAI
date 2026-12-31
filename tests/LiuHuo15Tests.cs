using System.Windows;
using TienLinh;
using Xunit;

public sealed class LiuHuo15Tests
{
    [Fact]
    public void ApprovedArtLoadsForEachLayer()
    {
        var pack=SpellPack.Load(Assets.Shared.Root);
        var fire=Assert.IsType<LiuHuo15Frames>(pack.Fire15);
        Assert.True(pack.Images["fire-ground-seal"].IsFrozen);
        Assert.True(pack.Images["fire-hand-shockwave"].IsFrozen);
        Assert.Equal(512,pack.Images["fire-hand-shockwave"].PixelWidth);
        Assert.Equal(768,pack.Images["fire-ground-seal"].PixelWidth);
        for(int variant=0;variant<2;variant++)
            for(int i=0;i<LiuHuo15Frames.FlightCount;i++)
                Assert.True(fire.FlightFrame(variant,i).IsFrozen);
        for(int i=0;i<LiuHuo15Frames.ImpactCount;i++)Assert.True(fire.ImpactFrame(i).IsFrozen);
        for(int i=0;i<LiuHuo15Frames.AuraCount;i++){
            Assert.True(fire.AuraFrame(true,i).IsFrozen);
            Assert.True(fire.AuraFrame(false,i).IsFrozen);
        }
    }

    [Fact]
    public void SmoothMovementAndRealImpactStaySynchronized()
    {
        Point previous=LiuHuo15Frames.Position(.48,0);
        double lastDistance=0;
        for(int ms=10;ms<=1080;ms+=10){
            var next=LiuHuo15Frames.Position(.48,ms);
            double distance=next.X-previous.X;
            Assert.Equal(distance,next.Y-previous.Y,9);
            Assert.True(distance>lastDistance);
            previous=next;lastDistance=distance;
        }
        Assert.Equal(new Point(.48,0),previous);
        Assert.Equal(1920,SpellKeyframeTiming.FireLaunchMs(0,0)+LiuHuo15Frames.FlightMs);
        Assert.Equal(64,LiuHuo15Frames.FlightFrameAt(1079,false));
        Assert.Equal(65,LiuHuo15Frames.FlightFrameAt(1080,false));
        Assert.Equal(96,LiuHuo15Frames.AuraFrameAt(1920,false));
        for(int wave=0;wave<SpellKeyframeTiming.AttackWaveCount;wave++){
            double launch=SpellKeyframeTiming.FireWaveMs(wave);
            Assert.Equal(1920,LiuHuo15Frames.AuraTimeAt(launch));
            Assert.Equal(5,SpellKeyframeTiming.Sample("LiuHuo",launch,SpellKeyframeTiming.FireDurationMs).Frame);
        }
    }

    [Fact]
    public void FireAuraSustainsBetweenReleasesWithoutRestartingIgnition(){
        double first=SpellKeyframeTiming.FireWaveMs(0),last=SpellKeyframeTiming.FireWaveMs(2);
        for(double t=first;t<last;t+=15)
            Assert.InRange(LiuHuo15Frames.AuraTimeAt(t),1920,2640);
        Assert.Equal(4800,LiuHuo15Frames.AuraTimeAt(SpellKeyframeTiming.FireDurationMs));
    }

    [Fact]
    public void HandShockwaveExpandsOncePerFireRelease()
    {
        for(int i=0;i<SpellKeyframeTiming.AttackWaveCount;i++){
            double launch=SpellKeyframeTiming.FireWaveMs(i);
            Assert.Null(SpellEngine.FireShockwaveAt(launch-1));
            var first=SpellEngine.FireShockwaveAt(launch+40)!.Value;
            var middle=SpellEngine.FireShockwaveAt(launch+180)!.Value;
            var final=SpellEngine.FireShockwaveAt(launch+560)!.Value;
            Assert.True(first.Radius<middle.Radius&&middle.Radius<final.Radius);
            Assert.True(first.Center.X<middle.Center.X&&middle.Center.X<final.Center.X);
            Assert.True(first.Opacity>.9&&final.Opacity<.05);
            Assert.Null(SpellEngine.FireShockwaveAt(launch+600));
        }
    }

    [Theory]
    [InlineData(1,false)]
    [InlineData(-1,false)]
    [InlineData(1,true)]
    public void CastDrawsBothLayersAndClears(int direction,bool reduced)
    {
        var pack=SpellPack.Load(Assets.Shared.Root);
        var engine=new SpellEngine();
        var foot=new Point(500,500);
        Assert.True(engine.Render(pack,SpellId.LiuHuo,1920,foot,200,direction,1,reduced,false));
        Assert.False(engine.Back.Bounds.IsEmpty);
        Assert.False(engine.Front.Bounds.IsEmpty);
        Assert.False(engine.Render(pack,SpellId.LiuHuo,SpellKeyframeTiming.FireDurationMs,foot,200,direction,1,reduced,false));
        Assert.True(engine.Back.Bounds.IsEmpty);
        Assert.True(engine.Front.Bounds.IsEmpty);
    }
}
