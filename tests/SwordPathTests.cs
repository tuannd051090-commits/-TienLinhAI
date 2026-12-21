using TienLinh;
using Xunit;

public class SwordPathTests
{
    [Theory]
    [InlineData(75)]
    [InlineData(610)]
    [InlineData(1600)]
    public void ContinuousThroughMountAndDescent(double distance){
        double d=SwordPath.Duration(distance,200);
        Assert.Equal((0d,0d),SwordPath.Sample(0,d));
        Assert.Equal((1d,0d),SwordPath.Sample(d+.04,d));
        foreach(double t in new[]{SwordPath.Mount,d-SwordPath.Dismount}){
            var a=SwordPath.Sample(t-.001,d);
            var b=SwordPath.Sample(t,d);
            var c=SwordPath.Sample(t+.001,d);
            Assert.True(a.Progress<b.Progress&&b.Progress<c.Progress);
            Assert.InRange(Math.Abs(c.Progress-2*b.Progress+a.Progress),0,1e-5);
            Assert.InRange(Math.Abs(c.Lift-2*b.Lift+a.Lift),0,.00005);
        }
    }
    [Fact] public void WakeFadesAfterDismount(){
        var pack=VfxPack.Load(Assets.Shared.Root);
        var fx=new VfxEngine();
        void Tick(Pose p,int t)=>fx.Update(pack,p,t,new(new(t/2,300),200,1),new());
        for(int i=0;i<=400;i+=50)Tick(Pose.Fly,i);
        Tick(Pose.Fall,450);Assert.True(fx.Ribbon.Count>1);
        Tick(Pose.Landing,620);Assert.True(fx.Ribbon.Count>1);
        Tick(Pose.Landing,840);Assert.Equal(0,fx.Ribbon.Count);
    }
}
