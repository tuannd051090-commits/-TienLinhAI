using TienLinh;
using Xunit;

public class SmoothTests
{
    [Theory]
    [InlineData(Pose.Fly)]
    [InlineData(Pose.Magic)]
    public void LateFramesReturnToTheOriginalCadence(Pose pose){
        var fx=new VfxEngine();
        var pack=VfxPack.Load(Assets.Shared.Root);
        double At(double t)=>fx.Update(pack,pose,t,new(new(t/4,200),200,1),new());
        Assert.Equal(1000d/30,At(0),5);
        Assert.Equal(2000d/30-47,At(47),5);
        Assert.Equal(1000d/30,At(500),5);
        Assert.Equal(1000d/30-5,At(505),5);
        if(pose==Pose.Magic){
            At(1600);
            Assert.True(fx.Front.Bounds.Width>200&&fx.Back.Bounds.Width>200);
            At(4250);
            Assert.True(fx.Front.Bounds.Width>200&&fx.Back.Bounds.Width>200);
            At(6000);
            Assert.True(fx.Front.Bounds.IsEmpty&&fx.Back.Bounds.IsEmpty);
        }
    }
}
