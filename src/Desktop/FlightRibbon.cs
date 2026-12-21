#if NET10_0_OR_GREATER
using System.Windows;
using System.Windows.Media;
namespace TienLinh;

internal sealed class FlightRibbon
{
    const double Lifetime=760;
    internal readonly record struct Knot(Point Position,double Time,double Radius,bool Start,double Energy);
    readonly Knot[] path=new Knot[112];
    int head,direction;
    double speed,height;
    internal int Count {get;private set;}
    internal Knot At(int i)=>path[(head+i)%path.Length];
    readonly record struct Flash(Point At,double Time,double Angle);
    readonly Queue<Flash> sparks=new();
    Flash ring;
    double acceleration,angle;
    internal double RingTime=>ring.Time;
    public void Clear(){
        head=Count=direction=0;speed=acceleration=0;
        sparks.Clear();ring=new(default,-10000,0);
    }
    public FlightRibbon()=>Clear();
    void Drop(){head=(head+1)%path.Length;Count--;}
    void Add(Knot k){
        if(Count==path.Length)Drop();
        path[(head+Count++)%path.Length]=k;
    }
    static double Smooth(double x)=>Route.Ease(Math.Clamp(x,0,1));
    // flight-vfx.json values in sprite heights and milliseconds.
    public void Track(double now,VfxEngine.Sample s,FlightConfig config){
        while(Count>0&&now-At(0).Time>=Lifetime)Drop();
        var point=s.Foot+new Vector(config.SwordTailOffsetH[0]*s.Height*s.Direction,config.SwordTailOffsetH[1]*s.Height);
        if(Count==0||height!=s.Height||now-At(Count-1).Time>220)Clear();
        height=s.Height;
        var last=Count==0?default:At(Count-1);
        var delta=point-last.Position;
        double dt=now-last.Time;
        if(direction!=s.Direction||delta.Length>2.8*height){
            if(direction==s.Direction)Clear();
            direction=s.Direction;speed=acceleration=0;
            Add(new(point,now,.027*height,true,0));return;
        }
        if(dt<=0||delta.Length<.004*height)return;
        double raw=delta.Length*1000/(dt*height);
        if(raw<.09)return;
        double old=speed,alpha=1-Math.Exp(-dt/config.VelocityFilterMs);
        speed+=(raw-speed)*alpha;
        acceleration+=((speed-old)*1000/dt-acceleration)*alpha;
        double boost=Smooth((speed-config.BoostStartHps)/(config.BoostFullHps-config.BoostStartHps));
        double next=Math.Atan2(delta.Y,delta.X);
        bool split=dt>160||(!last.Start&&Math.Cos(next-angle)<.15);
        angle=next;
        if(old<config.BoostStartHps&&speed>=config.BoostStartHps&&acceleration>=config.BoostMinAccelerationHps2&&now-ring.Time>=config.BoostCooldownMs)ring=new(point,now,angle);
        if(speed>config.BoostStartHps&&(sparks.Count==0||now-sparks.Last().Time>=180)){
            if(sparks.Count==3)sparks.Dequeue();
            sparks.Enqueue(new(point,now,angle));
        }
        int n=split?1:(int)Math.Ceiling(delta.Length/(.045*height));
        for(int i=1;i<=n;i++){
            double t=(double)i/n,e=last.Energy+(boost-last.Energy)*t;
            Add(new(last.Position+delta*t,last.Time+dt*t,height*(.027+.038*e),split,e));
        }
        double length=0;
        for(int i=Count-1;i>0&&!At(i).Start;i--){
            length+=(At(i).Position-At(i-1).Position).Length;
            if(length>2.8*height){while(i-->0)Drop();break;}
        }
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
    static readonly Brush Gold=Glow(184,255,220,149);
    public void Paint(VfxPack pack,DrawingContext dc,double now,double light,int quality){
        for(int first=0;first<Count;){
            int end=first;
            while(end+1<Count&&!At(end+1).Start)end++;
            if(end>first){
                dc.PushOpacity((.32+.50*At(end).Energy)*light*Math.Clamp(1-(now-At(end).Time)/Lifetime,0,1));
                if(quality>4)Band(dc,now,first,end,1.55,Violet);
                Band(dc,now,first,end,.88,Blue);
                if(quality>9)Band(dc,now,first,end,.48,Aqua);
                Band(dc,now,first,end,1,Core,0);
                if(quality>4){
                    Band(dc,now,first,end,.37,Gold,-.76);
                    Band(dc,now,first,end,.31,Aqua,1.1);
                }
                dc.Pop();
            }
            first=end+1;
        }
        if(Count<2)return;
        void Stamp(string id,Flash f,double width,double pivot,double opacity){
            if(opacity<=.001||!pack.Images.TryGetValue("flight-"+id,out var img))return;
            double h=width*img.PixelHeight/img.PixelWidth;
            dc.PushOpacity(Math.Clamp(opacity*light,0,1));
            dc.PushTransform(new RotateTransform(f.Angle*180/Math.PI,f.At.X,f.At.Y));
            dc.DrawImage(img,new Rect(f.At.X-width*pivot,f.At.Y-h/2,width,h));
            dc.Pop();dc.Pop();
        }
        var tip=At(Count-1);
        double fade=1-Smooth((now-tip.Time)/350);
        double t=(now-ring.Time)/480;
        if(t>=0&&t<1&&pack.Images.TryGetValue("flight-shock-ring",out var im))
            Stamp("shock-ring",ring,height*(.16+.33*Smooth(t))*im.PixelWidth/im.PixelHeight,.5,.78*Smooth(t*7)*(1-Smooth(t)));
        foreach(var f in sparks){
            t=(now-f.Time)/520;
            if(t<1)Stamp("sparks",f,height*.48*(1+.14*t),.86,.55*(1-Smooth(t)));
        }
        if(tip.Start)return;
        Stamp("core",new(tip.Position,now,angle),height*(.42+.31*tip.Energy),.92,.82*fade*Smooth(speed/.75));
        var origin=tip.Position-new Vector(.2*Math.Cos(angle),.2*Math.Sin(angle)+.1)*height;
        Stamp("speedlines",new(origin,now,angle),height*(.65+.65*tip.Energy),.84,.48*fade*tip.Energy);
    }
    void Band(DrawingContext dc,double now,int first,int end,double scale,Brush brush,double? offset=null){
        var shape=new StreamGeometry();
        using(var pen=shape.Open()){
            // Interpolate both edges through segment midpoints. Each sample
            // keeps its own emission energy even when the rider brakes.
            pen.BeginFigure(At(first).Position,true,true);
            for(int side=1;side>=-1;side-=2){
                Point prior=side==1?At(first).Position:At(end).Position;
                for(int i=side==1?first+1:end;i>first&&i<=end;i+=side){
                    var k=At(i);
                    var tangent=At(Math.Min(end,i+1)).Position-At(i-1).Position;
                    if(tangent.LengthSquared<.01)continue;
                    tangent.Normalize();
                    double life=Lifetime;
                    double fade=Route.Ease(Math.Clamp(1-(now-k.Time)/life,0,1));
                    double taper=Route.Ease(Math.Min(1,(k.Time-At(first).Time)/145));
                    var normal=new Vector(-tangent.Y,tangent.X);
                    double width=offset.HasValue?height*(.009+.007*k.Energy):k.Radius;
                    double shift=(offset??0)*height*(.013+.029*k.Energy);
                    var edge=k.Position+normal*((shift+side*scale*width)*fade*taper);
                    pen.QuadraticBezierTo(prior,prior+(edge-prior)*.5,true,true);
                    prior=edge;
                }
                pen.QuadraticBezierTo(prior,At(side==1?end:first).Position,true,true);
            }
        }
        shape.Freeze();dc.DrawGeometry(brush,null,shape);
    }
}
#endif
