#if NET10_0_OR_GREATER
using System.Windows;
using System.Windows.Media;
namespace TienLinh;

internal sealed partial class SpellEngine
{
    static readonly Color[] hues={Colors.DeepSkyBlue,Colors.OrangeRed,Colors.Gold,Colors.MediumPurple,Colors.HotPink};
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

    static void RenderArts(SpellId id,DrawingContext dc,bool back,double u,bool reduced,double opacity,TexFn tex,RayFn ray,SparkFn spark){
        int index=(int)id-(int)SpellId.BingJing;
        double fade=Env(u,0,.16,.77,1),open=Ramp(u,.06,.36);
        double time=reduced?.08*u:u;
        var light=lights[index];
        var ink=new Pen(new SolidColorBrush(hues[index]),.012);
        ink.Freeze();
        var fine=new Pen(Brushes.Ivory,.005);
        fine.Freeze();
        void Star(double x,double y,double size){
            dc.DrawEllipse(light,null,new(x,y),size,size);
            spark(x,y,size*.72,fade,index is 1 or 2);
        }
        dc.PushOpacity(opacity*fade);
        switch(id){
            case SpellId.BingJing:
                if(back){
                    tex("ice-stars",0,-.64,w:1.94,alpha:.72,rot:time);
                    tex("ground-ripple",0,0,w:1.8,alpha:.8);
                }
                int count=reduced?6:12;
                for(int i=0;i<count;i++){
                    double a=Tau*(i/(double)count+time*.56);
                    if((Math.Sin(a)<0)!=back)continue;
                    double x=.84*Math.Cos(a),y=-.38+.26*Math.Sin(a)-.22*Math.Cos(2*a);
                    double h=(.15+.13*Rand(i))*(reduced?1:open);
                    dc.PushTransform(new RotateTransform(24*Math.Cos(a),x,y));
                    var tip=new Point(x,y-h);
                    dc.DrawEllipse(light,null,new(x,y),.13,h*1.5);
                    dc.DrawLine(ink,tip,new(x,y+h));
                    foreach(int sign in new[]{-1,1}){
                        var edge=new Point(x+sign*.052,y+.04);
                        dc.DrawLine(fine,tip,edge);
                        dc.DrawLine(fine,edge,new(x,y+h));
                    }
                    dc.Pop();
                }
                break;
            case SpellId.LiuHuo:
                if(back)tex("gold-formation",0,0,w:1.45,alpha:.85);
                for(int i=0;i<(reduced?3:7);i++){
                    if((i%2==0)!=back)continue;
                    double q=reduced?.44+.24*Rand(i):Fract(u*1.55+i*.38197);
                    double x=-.53+i*(reduced?.67:.31)+q*.52,y=-1.73+1.72*q*q;
                    double tail=reduced?.22:.64;
                    dc.PushOpacity(Env(q,0,.17,.87,1));
                    for(int k=8;k>=0;k--){
                        double d=k*tail/8,r=.114*(1-k*.09);
                        dc.DrawEllipse(light,null,new(x-d*.38,y-d),r,r*1.42);
                    }
                    spark(x,y,.093,.95,true);
                    dc.Pop();
                    if(q>.82)tex("gold-shockwave",x,0,w:(q-.82)*4,h:(q-.82)*1.45,alpha:(1-q)*5);
                }
                break;
            case SpellId.JinZhong:
                if(back){
                    tex("celestial-halo",0,-.62,w:1.55,rot:time,alpha:.9);
                    tex("gold-formation",0,0,w:1.88,alpha:.94);
                }else{
                    double r=.77*(reduced?1:.78+.22*open);
                    var dome=new StreamGeometry();
                    using(var g=dome.Open()){
                        g.BeginFigure(new(-r,0),false,false);
                        g.BezierTo(new(-r,-1.86),new(r,-1.86),new(r,0),true,false);
                    }
                    dc.DrawGeometry(null,ink,dome);
                    dc.DrawEllipse(null,fine,new(0,0),r,.14);
                    for(int i=0;i<9;i++){
                        double a=Tau*(i/9d+time);
                        Star(r*Math.Cos(a),-.28+.14*Math.Sin(a),.066);
                    }
                    Star(0,-1.395,.16);
                }
                break;
            case SpellId.BeiDou:
                if(back){
                    tex("spirit-spiral",0,-.74,w:1.6,rot:-time,alpha:.48);
                    for(int i=0;i<(reduced?12:40);i++)
                        spark(2.6*Rand(i)-1.3,-1.85*Rand(i+51),.019+.025*Rand(i+4),.68);
                }else{
                    for(int i=0;i<7;i++){
                        var a=dipper[i];var b=dipper[i==6?3:i+1];
                        double f=reduced?1:Ramp(u,.045*i,.045*i+.12);
                        var end=a+(b-a)*f;
                        dc.DrawLine(ink,a,end);
                        ray(a.X,a.Y,end.X,end.Y,.024,.94);
                        Star(a.X,a.Y,.092+.038*Math.Cos(time*12+i));
                    }
                }
                break;
            case SpellId.LianHua:
                if(back){
                    tex("divine-lotus",0,-.04,w:1.64,scale:reduced?1:.5+.5*open,alpha:.94);
                    tex("gold-pillar",0,-.63,h:1.78,alpha:.44);
                }
                for(int i=0;i<(reduced?8:24);i++){
                    double q=Fract(Rand(i)+time*1.36),a=Tau*(Rand(i+23)+q);
                    if((Math.Sin(a)<0)!=back)continue;
                    double x=(.48+.32*q)*Math.Cos(a),y=.04-1.58*q;
                    dc.PushOpacity(Env(q,0,.18,.8,1));
                    dc.PushTransform(new RotateTransform(55*Math.Sin(a),x,y));
                    dc.DrawEllipse(light,null,new(x,y),.045,.104);
                    dc.DrawEllipse(Brushes.MistyRose,null,new(x,y),.013,.043);
                    dc.Pop();dc.Pop();
                }
                break;
        }
        dc.Pop();
    }
}
#endif
