using System.Windows;
using System.Windows.Media;
using TienLinh;
using Xunit;
public class RealmCenterTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void AllRealmsShareTheSameBodyCenter(int direction){
        var pack=VfxPack.Load(Assets.Shared.Root);
        Assert.Equal(8000,pack.Profiles["Breakthrough"].CycleMs);
        foreach(int realm in Enumerable.Range(1,14)){
            var fx=new VfxEngine();
            int halo=0,wave=0;
            void Visit(Drawing drawing,Matrix m){
                if(drawing is DrawingGroup g){
                    foreach(var c in g.Children)Visit(c,(g.Transform?.Value??Matrix.Identity)*m);
                }else if(drawing is ImageDrawing img){
                    var rect=img.Rect;
                    double u,v;
                    if((img.ImageSource==pack.Images["celestial-halo"]||img.ImageSource==pack.MagicImages["celestial-halo"])){u=269d/516;v=241d/520;halo++;}
                    else if((img.ImageSource==pack.Images["gold-shockwave"]||img.ImageSource==pack.MagicImages["gold-shockwave"])){u=246d/501;v=246d/496;wave++;}
                    else return;
                    var center=m.Transform(new Point(rect.Left+rect.Width*u,rect.Top+rect.Height*v));
                    Assert.Equal(-300,center.X,6);Assert.Equal(174,center.Y,6);
                }
            }
            for(int ms=0;ms<=8000;ms+=50){
                fx.Update(pack,Pose.Breakthrough,ms,new(new(-300,300),300,direction),new(),realm:realm);
                Visit(fx.Back,Matrix.Identity);
                if(!fx.Back.Bounds.IsEmpty)Assert.True(new Rect(-804,-330,1008,1008).Contains(fx.Back.Bounds),$"back {realm} {ms} {fx.Back.Bounds}");
                if(!fx.Front.Bounds.IsEmpty)Assert.True(new Rect(-555,-75,510,465).Contains(fx.Front.Bounds),$"front {realm} {ms} {fx.Front.Bounds}");
            }
            Assert.True(halo>140&&wave>45);
        }
    }
}
