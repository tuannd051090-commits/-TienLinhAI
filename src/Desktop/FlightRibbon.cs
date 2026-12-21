#if NET10_0_OR_GREATER
using System.Windows;
using System.Windows.Media;
namespace TienLinh;

internal sealed class FlightRibbon
{
    const double Lifetime=820;
    internal readonly record struct Knot(Point Position,double Time,double Radius,bool Start);
    readonly Knot[] path=new Knot[64];
    int head,direction;
    double speed,height;
    internal int Count {get;private set;}
    internal Knot At(int i)=>path[(head+i)%path.Length];
    public void Clear(){head=Count=direction=0;speed=0;}

    // Record the sword tail in absolute coordinates. Never bridge two flights.
    public void Track(double now,VfxEngine.Sample s){
        while(Count>0&&now-At(0).Time>=Lifetime){head=(head+1)%path.Length;Count--;}
        var point=s.Foot+new Vector(-.235*s.Height*s.Direction,-.009*s.Height);
        bool start=Count==0||direction!=s.Direction||height!=s.Height;
        if(!start){
            var last=At(Count-1);
            var dt=now-last.Time;
            double distance=(point-last.Position).Length;
            if(dt<=0||distance<.75)return;
            start=dt>220||distance>s.Height*1.4;
            if(!start){
                double target=Route.Ease(Math.Clamp(distance*1000/(dt*s.Height*2.65),0,1));
                speed+=(target-speed)*(1-Math.Exp(-dt/85));
            }
        }
        if(start)speed=0;
        direction=s.Direction;height=s.Height;
        if(Count==path.Length){head=(head+1)%path.Length;Count--;}
        path[(head+Count++)%path.Length]=new(point,now,s.Height*(.014+.065*speed),start);
    }

    internal Point Behind(double distance){
        var headPoint=At(Count-1).Position;
        for(int i=Count-1;i>0&&!At(i).Start;i--){
            var segment=At(i-1).Position-headPoint;
            double length=segment.Length;
            if(length>0&&distance<=length)return headPoint+segment*(distance/length);
            headPoint=At(i-1).Position;
            distance-=length;
        }
        return headPoint;
    }

    static SolidColorBrush Glow(byte alpha,byte r,byte g,byte b){
        var brush=new SolidColorBrush(Color.FromArgb(alpha,r,g,b));brush.Freeze();return brush;
    }
    static readonly Brush Violet=Glow(58,150,97,255),Blue=Glow(146,79,178,255),
        Aqua=Glow(220,144,245,255),Core=Glow(250,255,251,229);
    public void Paint(DrawingContext dc,double now,double light,int quality){
        for(int first=0;first<Count;){
            int end=first;
            while(end+1<Count&&!At(end+1).Start)end++;
            if(end>first){
                dc.PushOpacity(.82*light*Math.Clamp(1-(now-At(end).Time)/Lifetime,0,1));
                if(quality>4)Band(dc,now,first,end,1.55,Violet);
                Band(dc,now,first,end,.88,Blue);
                if(quality>9)Band(dc,now,first,end,.48,Aqua);
                Band(dc,now,first,end,.19,Core);
                dc.Pop();
            }
            first=end+1;
        }
    }
    void Band(DrawingContext dc,double now,int first,int end,double scale,Brush brush){
        var shape=new StreamGeometry();
        using(var pen=shape.Open()){
            pen.BeginFigure(At(first).Position,true,true);
            for(int side=1;side>=-1;side-=2){
                for(int i=side==1?first+1:end;i>first&&i<=end;i+=side){
                    var k=At(i);
                    var tangent=At(Math.Min(end,i+2)).Position-At(Math.Max(first,i-2)).Position;
                    if(tangent.LengthSquared<.01)continue;
                    tangent.Normalize();
                    double fade=Route.Ease(Math.Clamp(1-(now-k.Time)/Lifetime,0,1));
                    double taper=Route.Ease(Math.Min(1,(k.Time-At(first).Time)/150));
                    var normal=new Vector(-tangent.Y,tangent.X);
                    pen.LineTo(k.Position+normal*(side*scale*k.Radius*fade*taper),true,false);
                }
            }
        }
        shape.Freeze();dc.DrawGeometry(brush,null,shape);
    }
}
#endif
