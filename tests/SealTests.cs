using System.Windows;
using System.Windows.Media;
using TienLinh;
using Xunit;
public class SealTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void BothWavesRotateAroundTheFlower(int direction){
        var pack=VfxPack.Load(Assets.Shared.Root);
        var fx=new VfxEngine();
        var foot=new Point(-335,540);
        int hits=0;
        void Check(Drawing d,Matrix transform){
            if(d is DrawingGroup group){
                var next=(group.Transform?.Value??Matrix.Identity)*transform;
                foreach(var child in group.Children)Check(child,next);
            }else if(d is ImageDrawing img&&img.ImageSource==pack.MagicImages["magic-seal"]){
                var rect=img.Rect;
                var center=transform.Transform(new Point(rect.X+rect.Width/2,rect.Y+rect.Height*230/480));
                Assert.Equal(foot.X,center.X,6);
                Assert.Equal(foot.Y-120,center.Y,6);
                hits++;
            }
        }
        for(int ms=0;ms<=6000;ms+=50){
            fx.Update(pack,Pose.Magic,ms,new(foot,300,direction),new());
            Check(fx.Back,Matrix.Identity);
        }
        Assert.True(hits>110);
    }
}
