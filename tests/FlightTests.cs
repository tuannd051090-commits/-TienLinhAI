using TienLinh;
using Xunit;
public class FlightTests
{
    [Fact] public void EasesAtBothEnds(){
        Assert.Equal(0,Route.Flight(0));
        Assert.Equal(1,Route.Flight(1));
        Assert.True(Route.Flight(.1)<Route.Flight(.5)-Route.Flight(.4));
        Assert.True(1-Route.Flight(.9)<Route.Flight(.6)-Route.Flight(.5));
        for(int i=0;i<100;i++)Assert.True(Route.Flight(i*.01)<Route.Flight((i+1)*.01));
    }

    [Fact] public void RibbonWidensThenBreaksOnTurnAndExpires(){
        var fx=new VfxEngine();
        var pack=VfxPack.Load(Assets.Shared.Root);
        var settings=new VfxOptions();
        void Fly(int t,int x,int d=1)=>fx.Update(pack,Pose.Fly,t,new(new(x,100),200,d),settings);
        Fly(0,-120);Fly(50,-118);Assert.True(fx.Ribbon.RingTime<0);Fly(100,-72);Assert.Equal(100,fx.Ribbon.RingTime);
        var r=fx.Ribbon;
        Assert.True(r.Count>3);
        Assert.True(r.At(2).Radius>r.At(1).Radius);
        var first=r.At(0);
        Fly(150,-99,-1);
        Assert.True(r.At(r.Count-1).Start);
        Assert.Equal(first,r.At(0));
        Fly(1000,-99,-1);
        Assert.True(fx.Back.Bounds.IsEmpty);
        Fly(1050,-115,-1);
        settings.Trail=false;Fly(1100,-130,-1);
        Assert.Equal(0,r.Count);
        settings.Trail=true;settings.ReduceMotion=true;Fly(1200,-150,-1);
        Assert.Equal(0,r.Count);
    }
}
