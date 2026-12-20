using System.Drawing;
using Xunit;
using TienLinh;
public class Routes
{
    readonly Rectangle work=new(-1600,0,1600,900);
    [Fact] public void ClipAndFollow(){
        Rectangle area=new(-1700,300,700,350);
        Assert.True(Route.CanLand(area,work,180,210));
        Assert.Equal(-1600,Route.Left(area,work,180,0));
        Assert.Equal(-1180,Route.Left(area,work,180,1));
        area.Offset(200,45);
        Assert.Equal(-980,Route.Left(area,work,180,1));
    }
    [Theory]
    [InlineData(80,700)]
    [InlineData(300,100)]
    [InlineData(890,700)]
    public void RejectUnsafeEdge(int y,int width)=>
        Assert.False(Route.CanLand(new(-1300,y,width,400),work,180,210));
    [Fact] public void Jump(){
        Assert.Equal(0,Route.Arc(0,80));
        Assert.Equal(23,Route.Arc(.5,23));
        Assert.Equal(0,Route.Arc(1,80));
        Assert.Equal(1,Route.Ease(1));
        Assert.Equal(0,Route.Ease(0));
    }
}
