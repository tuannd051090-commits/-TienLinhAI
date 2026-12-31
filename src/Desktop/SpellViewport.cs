#if NET10_0_OR_GREATER
using System.Windows;
namespace TienLinh;

// Layer-specific bounds in units of character height. Padding accommodates
// moving particles, frame interpolation, and both facing directions.
internal static class SpellViewport
{
    internal static bool TryGet(SpellPack pack,SpellId spell,Point foot,double height,int direction,out Rect back,out Rect front,double swordRangeScale=1)
    {
        var bounds=spell switch{
            SpellId.WanJian=>(new Rect(-1.55,-2.12,7.05,3.02),new Rect(-.95,-1.75,6.55,2.65)),
            SpellId.ZiXiao=>(new Rect(-.90,-2.50,3.95,3.40),new Rect(-.55,-1.20,3.25,1.75)),
            SpellId.FaXiang=>(new Rect(-1.9,-3.85,3.8,4.85),new Rect(-1.95,-3.45,3.9,4.25)),
            SpellId.BingJing when pack.Ice23!=null=>(new Rect(-2.1,-2.1,4.2,3.10),new Rect(-1.7,-2.0,5.85,2.60)),
            SpellId.LiuHuo when pack.Fire15!=null=>(new Rect(-2.55,-3.05,7.15,3.7),new Rect(-.95,-1.45,2.15,1.85)),
            SpellId.JinZhong=>(new Rect(-1.05,-2.4,2.1,3.10),new Rect(-1.15,-1.6,2.3,2.1)),
            SpellId.BeiDou=>(new Rect(-1.45,-2.65,2.9,3.35),new Rect(-1.55,-1.95,2.65,2.50)),
            SpellId.LianHua when pack.Lotus28!=null=>(new Rect(-1.3,-1.8,2.6,2.5),new Rect(-1.3,-1.1,2.6,2)),
            _=>(Rect.Empty,Rect.Empty)
        };
        if(spell==SpellId.WanJian&&swordRangeScale<1){
            double right=SpellEngine.ScaleSwordX(SpellEngine.SwordFarTargetH,swordRangeScale)+.42;
            bounds=(new Rect(bounds.Item1.X,bounds.Item1.Y,right-bounds.Item1.X,bounds.Item1.Height),
                    new Rect(bounds.Item2.X,bounds.Item2.Y,right-bounds.Item2.X,bounds.Item2.Height));
        }
        back=World(bounds.Item1,foot,height,direction);
        front=World(bounds.Item2,foot,height,direction);
        return !back.IsEmpty&&!front.IsEmpty;
    }

    // Keep far targets on the active monitor without shrinking the original
    // summoning fan or bending the extra streams into one impact point.
    internal static double SwordRangeScale(double forwardSpace,double height)
    {
        if(height<=0)return 1;
        double available=forwardSpace/height-.42;
        return Math.Clamp((available-1.2)/(SpellEngine.SwordFarTargetH-1.2),.1,1);
    }

    static Rect World(Rect local,Point foot,double height,int direction)
    {
        if(local.IsEmpty)return Rect.Empty;
        double left=direction<0?-local.Right:local.Left;
        return new Rect(foot.X+left*height,foot.Y+local.Top*height,local.Width*height,local.Height*height);
    }
}
#endif
