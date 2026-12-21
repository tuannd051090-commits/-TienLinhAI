using TienLinh;
using Xunit;

public class MotionTests
{
    [Theory]
    [InlineData(1,1)]
    [InlineData(-1,1)]
    [InlineData(1,-1)]
    [InlineData(-1,-1)]
    public void SparksStayOnTheDiagonal(int x,int y){
        var fx=new VfxEngine();
        var pack=VfxPack.Load(Assets.Shared.Root);
        for(int i=0;i<=10;i++)
            fx.Update(pack,Pose.Fly,i*16,new(new(x*i*6,y*i*8),200,x),new());
        var r=fx.Ribbon;
        Assert.Equal(21,r.Count);
        var tip=r.At(r.Count-1).Position;
        Assert.Equal(60*x-.34*200*x,tip.X,5);
        Assert.Equal(80*y+.008*200,tip.Y,5);
        var back=tip-r.Behind(40);
        Assert.Equal(24*x,back.X,5);
        Assert.Equal(32*y,back.Y,5);
        for(int i=1;i<r.Count;i++)Assert.InRange((r.At(i).Position-r.At(i-1).Position).Length,0,9.001);
        Assert.InRange(r.RingTime,1,160);
    }

    [Fact] public void GroundMotionStartsAndStopsGradually(){
        Assert.Equal(0,Route.Ground(0));
        Assert.Equal(1,Route.Ground(1));
        for(int i=0;i<100;i++)Assert.True(Route.Ground(i*.01)<Route.Ground((i+1)*.01));
        Assert.True(Route.Ground(.05)<.02);
        Assert.True(Route.Ground(.95)>.98);
    }
}
