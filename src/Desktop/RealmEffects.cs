#if NET10_0_OR_GREATER
using System.Windows;
using System.Windows.Media;
namespace TienLinh;

internal static class RealmEffects
{
    // Trúc Cơ keeps the original composition. Higher realms
    // add an animated crest and an orbit behind the same character.
    internal record Theme(string Crest,string Satellite,int Count,double Turns,double Radius,double Tilt);
    internal static Theme? For(int index)=>Stage.All[index].Name switch{
        "Kim Đan"=>new("gold-glint","gold-glint",5,1,.67,.48),
        "Nguyên Anh"=>new("lotus-halo","butterflies",3,-.65,.75,.83),
        "Hóa Thần"=>new("magic-seal","spirit-spiral",4,1.1,.82,.62),
        "Luyện Hư"=>new("magic-ribbon","thought-orbs",6,-1.25,.91,.46),
        "Hợp Thể"=>new("lotus-ground-ring","divine-lotus",2,1.5,.78,.95),
        "Đại Thừa"=>new("divine-lotus","celebration-stars",7,.75,.95,.8),
        "Độ Kiếp"=>new("violet-lightning","heaven-lightning",4,-.35,.87,.55),
        "Chân Tiên"=>new("cloud-puff","butterflies",6,.65,.9,.45),
        "Huyền Tiên"=>new("ice-burst","ice-stars",8,-1.2,1,.86),
        "Kim Tiên"=>new("gold-formation","gold-glint",10,1.5,1.06,.65),
        "Thái Ất Kim Tiên"=>new("ice-lotus","magic-seal",5,-1.05,.98,.88),
        "Đại La Kim Tiên"=>new("magic-seal","lotus-halo",8,1.2,1.12,.82),
        "Đạo Tổ"=>new("celestial-halo","divine-lotus",9,-.85,1.14,1),
        _=>null
    };
    internal static void Paint(DrawingContext dc,VfxPack pack,int index,VfxEngine.Sample s,
        double phase,double light,double density,bool reduced,bool lightning){
        if(For(index) is not Theme theme||phase<=0||phase>=1)return;
        double pulse=Math.Sin(Math.PI*phase);
        double h=s.Height;
        var center=s.Foot-new Vector(0,.42*h);
        void Stamp(string id,Point at,double size,double opacity){
            if(id.EndsWith("lightning",StringComparison.Ordinal)&&(reduced||!lightning))id="ice-stars";
            if(!pack.Images.TryGetValue(id,out var image))return;
            double width=h*size,height=width*image.PixelHeight/image.PixelWidth;
            dc.PushOpacity(opacity*pulse*light);
            // The visible rings are not centered in their transparent PNGs.
            var (u,v)=id switch{
                "celestial-halo"=>(269d/516,241d/520),
                "gold-formation"=>(.5,157d/284),
                "lotus-halo"=>(238d/472,229d/471),
                "lotus-ground-ring"=>(.5,113d/231),
                "magic-seal"=>(.5,230d/480),
                _=>(.5,.5)
            };
            dc.DrawImage(image,new Rect(at.X-width*u,at.Y-height*v,width,height));
            dc.Pop();
        }
        Stamp(theme.Crest,center,reduced?1.15:1.18+.48*pulse,.72);
        int count=(int)Math.Ceiling(theme.Count*density);
        double radius=h*theme.Radius*(reduced?.78:.38+.62*pulse);
        for(int i=0;i<count;i++){
            double angle=2*Math.PI*((double)i/count+(reduced?0:theme.Turns*Route.Ease(phase)));
            var at=center+new Vector(s.Direction*radius*Math.Cos(angle),theme.Tilt*radius*Math.Sin(angle));
            Stamp(theme.Satellite,at,.19+.49/theme.Count,.86);
        }
    }
}
#endif
