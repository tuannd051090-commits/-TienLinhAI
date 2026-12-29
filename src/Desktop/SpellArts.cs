#if NET10_0_OR_GREATER
using System.Windows;
using System.Windows.Media;
namespace TienLinh;

internal sealed partial class SpellEngine
{
    static readonly Color[] hues={Color.FromRgb(117,207,255),Color.FromRgb(255,151,96),Color.FromRgb(255,210,129),Color.FromRgb(181,158,255),Color.FromRgb(255,167,209)};
    // Absolute coordinates follow the foot transform, including mirrored casts.
    static RadialGradientBrush PortraitMask(){
        var mask=new RadialGradientBrush{
            MappingMode=BrushMappingMode.Absolute,Center=new(0,-.58),GradientOrigin=new(0,-.58),
            RadiusX=.41,RadiusY=.61
        };
        mask.GradientStops.Add(new(Colors.Transparent,0));
        mask.GradientStops.Add(new(Colors.Transparent,.48));
        mask.GradientStops.Add(new(Color.FromArgb(72,255,255,255),.74));
        mask.GradientStops.Add(new(Colors.White,1));
        mask.Freeze();
        return mask;
    }
    static readonly Brush portraitMask=PortraitMask();
    static RadialGradientBrush Aura(Color c){
        var brush=new RadialGradientBrush(c,Color.FromArgb(0,c.R,c.G,c.B));
        brush.Freeze();
        return brush;
    }
    static readonly Brush[] auras=hues.Select(Aura).ToArray();
    static readonly Brush shade=Aura(Color.FromRgb(40,27,66));
    static readonly Point[] dipper={new(-1.13,-1.12),new(-.84,-1.31),new(-.51,-1.23),new(-.19,-1.46),new(.32,-1.55),new(.71,-1.19),new(.08,-1.06)};
    static RadialGradientBrush Glow(Color color){
        var brush=new RadialGradientBrush();
        brush.GradientStops.Add(new(Colors.White,0));
        brush.GradientStops.Add(new(color,.32));
        brush.GradientStops.Add(new(Color.FromArgb(0,color.R,color.G,color.B),1));
        brush.Freeze();
        return brush;
    }
    static readonly RadialGradientBrush[] lights=hues.Select(Glow).ToArray();

    internal static Point FireballPosition(double target,double progress){
        // v13 preserves the 45 degree line while accelerating from 0.3 to 2.4 times mean speed.
        double distance=.30*progress+.70*progress*progress*progress;
        double remaining=2.08*(1-distance);
        return new Point(target-remaining,-remaining);
    }

    static void RenderArts(SpellId id,DrawingContext dc,bool back,double u,bool reduced,double opacity,TexFn tex,RayFn ray,SparkFn spark){
        int index=(int)id-(int)SpellId.BingJing;
        double fade=id==SpellId.LiuHuo?Env(u,0,.075,.935,1):Env(u,0,.16,.77,1),open=Ramp(u,.06,.36);
        double time=reduced?.08*u:u;
        var light=lights[index];
        var ink=new Pen(new SolidColorBrush(hues[index]),.012);
        ink.Freeze();

        void Star(double x,double y,double size){
            dc.DrawEllipse(light,null,new(x,y),size,size);
            spark(x,y,size*.72,1,index is 1 or 2);
        }
        dc.PushOpacity(opacity*fade);
        if(back){
            dc.PushOpacity(.32);
            dc.DrawEllipse(auras[index],null,new(0,-.4),.77,.82);
            dc.Pop();
        }else dc.PushOpacityMask(portraitMask);
        switch(id){

            case SpellId.BingJing:
                if(back){
                    tex("snow",0,0,w:1.32,h:.49,scale:.63+.37*open,alpha:.83);
                    tex("stream",0,-.83,w:1.24,h:1.72,rot:.13*Math.Sin(time*Tau),alpha:.68);
                }else tex("stream",0,-.055,w:1.1,h:.25,rot:-.10,alpha:.34);
                int count=reduced?6:12;
                for(int i=0;i<count;i++){
                    double a=Tau*(i/(double)count+time*.65);
                    double z=Math.Sin(a);
                    if((z<0)!=back)continue;
                    double rise=.5+.5*Math.Cos(2*a+time*Tau);
                    double x=.61*Math.Cos(a),y=-.25-1.26*rise;
                    y=Mix(Math.Min(y,-1.04-.28*rise),y,Ramp(Math.Abs(x),.23,.43));
                    double h=(.24+.22*Rand(i))*(.84+.18*z);
                    tex("frost",x,y,h:h,rot:.19*Math.Cos(a),alpha:.87+.12*z);
                    spark(x,y-h*.39,.039,.88);
                }
                break;
            case SpellId.LiuHuo:
                // Two staggered salvos. No wrapping mid-flight or rotating the tail.
                int lanes=reduced?3:7;
                for(int wave=0;wave<(reduced?1:2);wave++){
                    for(int i=0;i<lanes;i++){
                        int lane=reduced?i*3:(3*i+wave*2)%7;
                        double target=.48+.54*lane;
                        double age=reduced?u-.10:(u*4800-SpellKeyframeTiming.FireLaunchMs(wave,i))/4800;
                        double flight=reduced?.30:.225;
                        if(age<0||age>flight+.104)continue;
                        double q=Clamp(age/flight);
                        var pos=reduced?new Point(target-2.08*(1-q),-2.08*(1-q)):FireballPosition(target,q);
                        double size=.59+.32*Rand(lane+wave*7);
                        // The reference canvas is sampled at 60 fps; the last frames
                        // leave only trailing embers after the head reaches the ground.
                        double sinceHit=(age-flight)*4.8;
                        if(back){
                            int frame=age<flight?Math.Min(64,(int)(q*64.8)):65+(int)(sinceHit*60);
                            if(frame<90)
                                tex($"liu-flight-{frame}",pos.X,pos.Y,w:4.5*size,rot:Math.PI/4,
                                    px:480d/576,py:.5,alpha:reduced?.76:1);
                        }else if(sinceHit>=0){
                            int frame=Math.Min(29,(int)(sinceHit*60));
                            tex($"liu-hit-{frame}",target,0,w:208d/136,px:.5,py:132d/208,alpha:reduced?.60:1);
                        }
                    }
                }
                if(!back){
                    dc.PushOpacity(.20);
                    dc.DrawEllipse(auras[index],null,new(0,-.30),.83,.83);
                    dc.Pop();
                }
                break;
            case SpellId.JinZhong:
                double height=1.84,baseY=reduced?.13:.13-.4*(1-open);
                if(back){
                    tex("bell",0,baseY,w:1.49,h:height,py:1,alpha:.92);
                    tex("gold-formation",0,.025,w:1.53,h:.34,alpha:.85);
                }else{
                    tex("gold-glint",0,-1.26,w:.18,alpha:.72);
                    for(int i=0;i<9;i++){
                        double a=Tau*(i/9d+time*.61);
                        Star(.59*Math.Cos(a),-.23+.15*Math.Sin(a),.056+.018*Math.Sin(a));
                    }
                    for(int i=0;i<2;i++){
                        double q=Fract(time*2.2+.5*i);
                        tex("gold-shockwave",0,0,w:1.16+.65*q,h:.24+.17*q,alpha:.46*(1-q));
                    }
                }
                break;
            case SpellId.BeiDou:
                if(back){
                    tex("galaxy",0,-1.21,w:1.65,rot:-time*1.45,alpha:.63);
                    tex("stream",0,-.17,w:1.31,h:.53,alpha:.48,rot:.12*Math.Cos(time*Tau));
                    for(int i=0;i<(reduced?14:48);i++)
                        spark(2.36*Rand(i)-1.18,-1.85*Rand(i+51),.015+.021*Rand(i+4),.55+.4*Math.Cos(i+time*13));
                }else{
                    for(int i=0;i<7;i++){
                        var a=dipper[i];var b=dipper[i==6?3:i+1];
                        double f=reduced?1:Ramp(u,.045*i,.045*i+.12);
                        var end=a+(b-a)*f;
                        dc.DrawLine(ink,a,end);
                        ray(a.X,a.Y,end.X,end.Y,.024,.94);
                        Star(a.X,a.Y,.102+.038*Math.Cos(time*12+i));
                    }
                    Star(.31,-.44,.092);
                    ray(.31,-.44,.39,-1.13,.012,.45);
                }
                break;
            case SpellId.LianHua:
                if(back){
                    tex("jade",0,-.82,w:1.38,h:1.78,rot:.16*Math.Sin(time*Tau),alpha:.66);
                    tex("lotus",0,.23,w:1.53,h:.93,py:1,scale:.44+.56*open);
                }else{
                    tex("lotus",0,.235,w:1.43,h:.43,py:1,alpha:.80,scale:.44+.56*open);
                    tex("jade",0,.13,w:1.5,h:.3,alpha:.34);
                }
                for(int i=0;i<(reduced?8:22);i++){
                    double q=Fract(Rand(i)+time*1.25),a=Tau*(Rand(i+23)+q);
                    if((Math.Sin(a)<0)!=back)continue;
                    double x=(.51+.28*q)*Math.Cos(a),y=.05-1.81*q;
                    if(!back&&Math.Abs(x)<.29&&y<-.32&&y>-.98)continue;
                    dc.PushOpacity(Env(q,0,.18,.8,1));
                    dc.PushTransform(new RotateTransform(64*Math.Sin(a),x,y));
                    dc.DrawEllipse(light,null,new(x,y),.044,.092);
                    dc.DrawEllipse(Brushes.MistyRose,null,new(x,y),.015,.047);
                    dc.Pop();dc.Pop();
                }
                break;
        }
        if(back){
            // Keep the silhouette legible even over the lit interior of the bell.
            dc.PushOpacity(.49);
            dc.DrawEllipse(shade,null,new(0,-.48),.47,.64);
            dc.Pop();
        }else{
            dc.Pop(); // portrait mask
            dc.PushOpacity(.20);
            dc.DrawEllipse(auras[index],null,new(0,-.06),.47,.30);
            dc.Pop();
        }
        dc.Pop();
    }
}
#endif
