#if NET10_0_OR_GREATER
using System.Windows;
using System.Windows.Media;

namespace TienLinh;

public enum SpellId { WanJian, ZiXiao, FaXiang, BingJing, LiuHuo, JinZhong, BeiDou, LianHua }

internal sealed partial class SpellEngine
{
    internal readonly DrawingGroup Back=new(),Front=new();

    static readonly RadialGradientBrush[] castLights=Array.ConvertAll(
        new[]{"#94E5FF","#DF97FF","#FFE497","#8EE8FF","#FFAA52","#FFD672","#CFAFFF","#FFABD6"},hex=>{
            var c=(Color)ColorConverter.ConvertFromString(hex);
            var brush=new RadialGradientBrush(c,Color.FromArgb(0,c.R,c.G,c.B));
            brush.Freeze();
            return brush;
        });
    static readonly LinearGradientBrush FireForceBrush=CreateFireForceBrush();
    static readonly StreamGeometry FireForceShape=CreateFireForceShape();
    static readonly StreamGeometry FireForceStreaks=CreateFireForceStreaks();
    static LinearGradientBrush CreateFireForceBrush(){
        var brush=new LinearGradientBrush{StartPoint=new Point(0,.5),EndPoint=new Point(1,.5)};
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(255,255,247,194),0));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(235,255,188,66),.27));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(125,255,90,19),.65));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(0,255,55,9),1));
        brush.Freeze();
        return brush;
    }

    static StreamGeometry CreateFireForceShape(){
        var g=new StreamGeometry();
        using(var c=g.Open()){
            c.BeginFigure(new Point(0,0),true,true);
            c.QuadraticBezierTo(new Point(.18,-.65),new Point(.55,-.29),true,false);
            c.LineTo(new Point(1,-.42),true,false);
            c.QuadraticBezierTo(new Point(.67,-.08),new Point(.43,0),true,false);
            c.QuadraticBezierTo(new Point(.76,.15),new Point(.92,.43),true,false);
            c.QuadraticBezierTo(new Point(.39,.19),new Point(.25,.40),true,false);
            c.QuadraticBezierTo(new Point(.09,.51),new Point(0,0),true,false);
        }
        g.Freeze();
        return g;
    }

    static StreamGeometry CreateFireForceStreaks(){
        var g=new StreamGeometry();
        using(var c=g.Open()){
            void Streak(Point origin,Point tip,Point edge){
                c.BeginFigure(origin,true,true);
                c.LineTo(tip,true,false);
                c.LineTo(edge,true,false);
            }
            Streak(new Point(.02,-.03),new Point(1,-.015),new Point(.16,.045));
            Streak(new Point(.07,-.06),new Point(.76,-.36),new Point(.24,-.17));
            Streak(new Point(.05,.05),new Point(.88,.25),new Point(.23,.12));
            Streak(new Point(.19,-.14),new Point(.94,-.27),new Point(.37,-.16));
            Streak(new Point(.23,.11),new Point(.69,.36),new Point(.38,.16));
        }
        g.Freeze();
        return g;
    }

    static void DrawFireGround(DrawingContext dc,SpellPack pack,double ms,double opacity,SpellBeat beat){
        if(!pack.Images.TryGetValue("fire-ground-seal",out var seal))return;
        double alpha=Env(ms,0,330,SpellKeyframeTiming.FireDurationMs-600,SpellKeyframeTiming.FireDurationMs);
        if(alpha<=.001)return;
        dc.PushOpacity(Clamp(opacity*alpha*(.55+.35*beat.Pulse)));
        dc.PushTransform(new TranslateTransform(0,.025));
        dc.PushTransform(new ScaleTransform(1,.29));
        dc.PushTransform(new RotateTransform(ms/62));
        dc.DrawImage(seal,new Rect(-1.0,-1.0,2.0,2.0));
        dc.Pop();dc.Pop();dc.Pop();dc.Pop();
        if(beat.Pulse>.02){
            double spread=1+.17*(1-beat.Pulse);
            dc.PushOpacity(.20*opacity*alpha*beat.Pulse);
            dc.PushTransform(new TranslateTransform(0,.025));
            dc.PushTransform(new ScaleTransform(1,.29));
            dc.DrawImage(seal,new Rect(-spread,-spread,spread*2,spread*2));
            dc.Pop();dc.Pop();dc.Pop();
        }
    }

    static void DrawCastLight(DrawingContext dc,SpellId id,SpellBeat b,double opacity,double h,bool clarity){
        var glow=castLights[(int)id];
        void Light(double x,double y,double r,double a,Brush? brush=null){
            if(a<.001)return;
            dc.PushOpacity(Clamp(opacity*(clarity?SpellClarity.Opacity(a):a)));
            dc.DrawEllipse(brush??glow,null,new Point(x,y),r,r);
            dc.Pop();
        }
        double pulse=b.Pulse;
        if(id==SpellId.LiuHuo){
            Light(.0294,-.382,.135,.68*b.Charge);
            const double handX=.205,handY=-.455;
            Light(handX,handY,.20,.75*pulse);
            if(pulse>.003){
                dc.PushOpacity(Clamp(opacity*pulse));
                dc.PushTransform(new TranslateTransform(handX,handY));
                dc.PushTransform(new RotateTransform(-16));
                dc.PushTransform(new ScaleTransform(.55+.38*(1-pulse),.14+.07*(1-pulse)));
                dc.PushOpacity(.46);
                dc.DrawGeometry(FireForceBrush,null,FireForceShape);
                dc.Pop();
                dc.DrawGeometry(FireForceBrush,null,FireForceStreaks);
                dc.Pop();dc.Pop();dc.Pop();
                dc.PushTransform(new MatrixTransform(.055,0,0,.055,handX,handY));
                dc.DrawGeometry(Brushes.Ivory,null,SparkGeometry);
                dc.Pop();dc.Pop();
            }
            return;
        }
        bool sword=id==SpellId.WanJian,avatar=id==SpellId.FaXiang;
        Light(sword?.19:.034,-.38,.135,b.Charge*.88);
        if(avatar)Light(0,-.44,.38,b.Meditation*.34*(1-b.Return));
        double x=sword?.214:avatar?0:.2,y=avatar?-.46:-.441;
        Light(x,y,.24+.14*pulse,pulse*.96);
        if(pulse>.01 && h>0){
            double rad=.06+.42*(1-pulse);
            dc.PushOpacity(.64*pulse*opacity);
            dc.DrawEllipse(null,new Pen(new SolidColorBrush(glow.GradientStops[0].Color),1.45/h),new Point(x,y),rad,rad);
            dc.DrawEllipse(Brushes.Ivory,null,new Point(x,y),4*pulse/h,4*pulse/h);
            dc.Pop();
        }
    }

    const double Tau=Math.PI*2;
    static double Clamp(double x,double a=0,double b=1)=>Math.Min(b,Math.Max(a,x));
    static double Mix(double a,double b,double t)=>a+(b-a)*t;
    static double Smooth(double x){x=Clamp(x);return x*x*(3-2*x);}
    static double Ramp(double t,double a,double b)=>Smooth((t-a)/(b-a));
    static double Env(double t,double a,double b,double c,double d)=>Ramp(t,a,b)*(1-Ramp(t,c,d));
    static double Fract(double x)=>x-Math.Floor(x);
    static double Rand(int i)=>Fract(Math.Sin((i+1)*127.1+91.13)*43758.5453);
    static double LerpAngle(double a,double b,double t)=>a+(((b-a+Math.PI)%Tau+Tau)%Tau-Math.PI)*t;

    static readonly SolidColorBrush SparkGold=FrozenBrush(255,255,237,198);
    static readonly SolidColorBrush SparkIce=FrozenBrush(255,217,237,255);
    static readonly Color RayStart=Color.FromArgb(0,151,172,255);
    static readonly Color RayMid=Color.FromArgb(102,152,191,255);
    static readonly Color RayEnd=Color.FromRgb(230,251,255);

    static readonly LinearGradientBrush RayGradient=CreateRayGradient();
    static readonly StreamGeometry RayTriangle=CreateRayTriangle();

    static LinearGradientBrush CreateRayGradient(){
        var brush=new LinearGradientBrush{MappingMode=BrushMappingMode.Absolute,StartPoint=new Point(0,0),EndPoint=new Point(1,0)};
        brush.GradientStops.Add(new GradientStop(RayStart,0));
        brush.GradientStops.Add(new GradientStop(RayMid,.58));
        brush.GradientStops.Add(new GradientStop(RayEnd,1));
        brush.Freeze();
        return brush;
    }

    static StreamGeometry CreateRayTriangle(){
        var geometry=new StreamGeometry();
        using(var ctx=geometry.Open()){
            ctx.BeginFigure(new Point(0,0),true,true);
            ctx.LineTo(new Point(1,.5),true,false);
            ctx.LineTo(new Point(1,-.5),true,false);
        }
        geometry.Freeze();
        return geometry;
    }

    static readonly StreamGeometry SparkGeometry=CreateSparkGeometry();
    static StreamGeometry CreateSparkGeometry(){
        var geometry=new StreamGeometry();
        using(var gc=geometry.Open()){
            gc.BeginFigure(new Point(0,-1),true,true);
            gc.QuadraticBezierTo(new Point(.16,-.13),new Point(.68,0),true,false);
            gc.QuadraticBezierTo(new Point(.12,.10),new Point(0,1),true,false);
            gc.QuadraticBezierTo(new Point(-.11,.11),new Point(-.68,0),true,false);
            gc.QuadraticBezierTo(new Point(-.17,-.13),new Point(0,-1),true,false);
        }
        geometry.Freeze();
        return geometry;
    }

    static SolidColorBrush FrozenBrush(byte a,byte r,byte g,byte b){
        var br=new SolidColorBrush(Color.FromArgb(a,r,g,b));
        br.Freeze();
        return br;
    }

    public void Clear(){
        Back.Children.Clear();
        Front.Children.Clear();
    }

    public bool Render(SpellPack? pack,SpellId id,double elapsedMs,Point foot,double H,int direction,double opacity,bool reduced,bool hidden,double swordRangeScale=1){
        if(pack==null||hidden||!(H>0)||!pack.Spells.TryGetValue(id.ToString(),out var p)){
            Clear();return false;
        }
        if(elapsedMs<0||elapsedMs>=p.DurationMs){
            Clear();return false;
        }
        var beat=SpellKeyframeTiming.Sample(id.ToString(),elapsedMs,p.DurationMs);
        int dir=direction<0?-1:1;
        // V2 fades the entire composited layer once, including overlapping textures.
        bool layered=id>=SpellId.BingJing;
        double alphaScale=layered?1:Clamp(opacity);
        var sampling=layered||pack.EnhancedClarity?BitmapScalingMode.HighQuality:BitmapScalingMode.Unspecified;
        if(RenderOptions.GetBitmapScalingMode(Back)!=sampling)RenderOptions.SetBitmapScalingMode(Back,sampling);
        if(RenderOptions.GetBitmapScalingMode(Front)!=sampling)RenderOptions.SetBitmapScalingMode(Front,sampling);
        using var back=Back.Open();
        using var front=Front.Open();

        void PaintLayer(DrawingContext dc,bool isBack){
            dc.PushTransform(new TranslateTransform(foot.X,foot.Y));
            dc.PushTransform(new ScaleTransform(H*dir,H));
            if(id==SpellId.BingJing&&pack.Ice23 is { } ice){
                ice.Paint(dc,isBack,elapsedMs,opacity,reduced);
                dc.Pop();
                dc.Pop();
                return;
            }
            if(id==SpellId.LiuHuo&&pack.Fire15 is { } fire){
                if(isBack)DrawFireGround(dc,pack,elapsedMs,opacity,beat);
                fire.Paint(dc,isBack,elapsedMs,opacity,reduced,p.BoundsH);
                if(!isBack)DrawCastLight(dc,id,beat,Clamp(opacity),H,pack.EnhancedClarity);
                dc.Pop();
                dc.Pop();
                return;
            }
            if(id==SpellId.LianHua&&pack.Lotus28 is { } lotus){
                lotus.Paint(dc,isBack,elapsedMs,opacity,reduced);
                dc.Pop();
                dc.Pop();
                return;
            }

            void Tex(string texId,double x,double y,double? w=null,double? h=null,double scale=1,double rot=0,double alpha=1,double px=.5,double py=.5){
                if(alpha<=.001||!pack.Images.TryGetValue(texId,out var im))return;
                double ww=w??(h!.Value*im.PixelWidth/im.PixelHeight);
                double hh=h??(ww*im.PixelHeight/im.PixelWidth);
                ww*=scale;hh*=scale;
                dc.PushOpacity(Clamp((pack.EnhancedClarity?SpellClarity.Opacity(alpha):alpha)*alphaScale));
                dc.PushTransform(new TranslateTransform(x,y));
                if(rot!=0)dc.PushTransform(new RotateTransform(rot*180/Math.PI));
                dc.DrawImage(im,new Rect(-ww*px,-hh*py,ww,hh));
                if(rot!=0)dc.Pop();
                dc.Pop();
                dc.Pop();
            }

            void Ray(double x0,double y0,double x1,double y1,double w,double alpha){
                double dx=x1-x0,dy=y1-y0,d=Math.Sqrt(dx*dx+dy*dy);
                if(alpha<=.001||d<.002)return;
                dc.PushOpacity(Clamp((pack.EnhancedClarity?SpellClarity.Opacity(alpha):alpha)*alphaScale));
                dc.PushTransform(new MatrixTransform(dx,dy,-dy/d*w,dx/d*w,x0,y0));
                dc.DrawGeometry(RayGradient,null,RayTriangle);
                dc.Pop();
                dc.Pop();
            }

            void Spark(double x,double y,double size,double alpha,bool gold=false){
                if(alpha<.003)return;
                dc.PushOpacity(Clamp((pack.EnhancedClarity?SpellClarity.Opacity(alpha):alpha)*alphaScale));
                dc.PushTransform(new MatrixTransform(size,0,0,size,x,y));
                dc.DrawGeometry(gold?SparkGold:SparkIce,null,SparkGeometry);
                dc.Pop();
                dc.Pop();
            }

            switch(id){
                case SpellId.WanJian:
                    RenderWanJian(isBack,elapsedMs,p,reduced,Tex,Ray,Spark,swordRangeScale);
                    break;
                case SpellId.ZiXiao:
                    RenderZiXiao(isBack,elapsedMs,p,reduced,Tex,Spark);
                    break;
                default:
                    RenderArts(id,dc,isBack,beat.Phase,reduced,Clamp(opacity)*beat.Strength,Tex,Ray,Spark);
                    break;
                case SpellId.FaXiang:
                    RenderFaXiang(isBack,elapsedMs,p,reduced,Tex,Spark);
                    break;
            }
            if(!isBack)DrawCastLight(dc,id,beat,Clamp(opacity)*(reduced?.45:1),H,pack.EnhancedClarity);

            dc.Pop();
            dc.Pop();
        }

        PaintLayer(back,true);
        PaintLayer(front,false);
        return true;
    }

    delegate void TexFn(string id,double x,double y,double? w=null,double? h=null,double scale=1,double rot=0,double alpha=1,double px=.5,double py=.5);
    delegate void RayFn(double x0,double y0,double x1,double y1,double w,double alpha);
    delegate void SparkFn(double x,double y,double size,double alpha,bool gold=false);

    internal readonly record struct SwordSample(double X,double Y,double Rot,double Alpha,double Size,double Phase,double Rel);

    static SwordSample? SampleSword(int i,int n,double t,SpellDef p,int wave){
        double release=SpellKeyframeTiming.SwordWaveMs(wave,p.ReleaseStartMs);
        double born=wave==0?620+i*52:release-550+i*16;
        double rel=release+(n-1-i)*p.ReleaseIntervalMs,flight=p.ProjectileFlightMs;
        double slot=(double)i/(n-1);
        (double X,double Y,double Rot) Orbit(double at){
            double a=Mix(-2.91,-.23,slot)+.045*Math.Sin(at/540+i*.32),r=1.07+(i%2)*.085;
            return (r*Math.Cos(a),-.49+r*.94*Math.Sin(a),a+Math.PI/2);
        }
        var cur=Orbit(Math.Min(t,rel));
        double vis=Ramp(t,born,born+490),size=Mix(.27,.52,vis),phase=(t-rel)/flight;
        if(t<born||phase>=1)return null;
        if(phase>=0){
            double u=Clamp(phase),turn=Smooth(u/.24),e=.14*u+.86*u*u,endpoint=p.ProjectileRangeH-.07*(i%3);
            cur=(Mix(cur.X,endpoint,e),Mix(cur.Y,-.39-(slot-.5)*.76,Smooth(u))-.09*Math.Sin(Math.PI*u),LerpAngle(cur.Rot,Math.PI/2,turn));
            vis*=1-Ramp(u,.73,1);
            size*=1-.05*u;
        }else{
            double k=Mix(.36,1,vis);
            cur=(cur.X*k,-.47+(cur.Y+.47)*k,cur.Rot);
        }
        return new(cur.X,cur.Y,cur.Rot,vis,size,phase,rel);
    }

    static readonly Point[,] SwordTargets={
        {new(4.62,-1.29),new(4.89,-1.40),new(5.15,-1.27)},
        {new(4.67,-.61),new(4.96,-.47),new(5.18,-.58)},
        {new(4.58,-.10),new(4.87,.05),new(5.13,-.04)}
    };
    internal const double SwordFarTargetH=5.18;
    internal static double ScaleSwordX(double x,double rangeScale)=>x<=1.2?x:1.2+(x-1.2)*rangeScale;
    internal static Point SwordImpactTarget(int i,int stream,double rangeScale=1){
        var target=SwordTargets[stream+1,i%3];
        return new Point(ScaleSwordX(target.X,rangeScale),target.Y);
    }

    internal static SwordSample? SampleSwordConvergence(int i,int n,double t,SpellDef p,int wave,int stream=0,double rangeScale=1){
        if(SampleSword(i,n,t,p,wave) is not SwordSample q)return null;
        if(stream!=0){
            if(q.Phase<0||q.X<.55)return null;
            double split=Smooth((q.X-.55)/.80),slot=(double)i/(n-1)-.5;
            double destination=(stream<0?-1.43:-.18)-slot*.16;
            q=q with { Y=Mix(q.Y,destination,split), Alpha=q.Alpha*Smooth((q.X-.55)/.34) };
        }
        if(q.Phase<0)return q;
        q=q with { X=ScaleSwordX(q.X,rangeScale) };
        double u=q.Phase;
        var target=SwordImpactTarget(i,stream,rangeScale);
        double tipX=q.X+Math.Sin(q.Rot)*q.Size*.5,tipY=q.Y-Math.Cos(q.Rot)*q.Size*.5;
        double gather=Smooth((u-.38)/.62);
        double tx=Mix(tipX,target.X,gather),ty=Mix(tipY,target.Y,gather);
        double aim=Math.Atan2(target.Y-tipY,target.X-tipX)+Math.PI/2;
        double rot=LerpAngle(q.Rot,aim,Smooth((u-.38)/.38));
        double visible=1-Ramp(u,.93,1);
        double alpha=u<.62?q.Alpha:Mix(q.Alpha,visible,Ramp(u,.62,.77));
        return q with { X=tx-Math.Sin(rot)*q.Size*.5, Y=ty+Math.Cos(rot)*q.Size*.5, Rot=rot, Alpha=alpha };
    }

    static void RenderWanJian(bool isBack,double t,SpellDef p,bool reduced,TexFn tex,RayFn ray,SparkFn spark,double rangeScale){
        int n=p.SwordCount;
        double charge=Env(t,0,800,p.DurationMs-1250,p.DurationMs-100),seal=Env(t,310,950,p.DurationMs-1350,p.DurationMs-200);
        if(isBack){
            tex("gold-formation",0,.035,w:1.9,h:.57,scale:.9+.12*charge,alpha:.75*charge);
            tex("sword-seal",0,-.58,w:1.64,rot:t/7600*Tau,alpha:.54*seal);
            for(int wave=0;wave<SpellKeyframeTiming.AttackWaveCount;wave++)
            for(int i=0;i<n;i++){
                void DrawSword(int stream){
                    if(SampleSwordConvergence(i,n,t,p,wave,stream,rangeScale) is not SwordSample s||s.Alpha<(stream==0?.001:.003))return;
                    if(s.Phase>=0&&SampleSwordConvergence(i,n,Math.Max(s.Rel,t-195),p,wave,stream,rangeScale) is SwordSample pr){
                        double x=s.X-Math.Sin(s.Rot)*s.Size*.26,y=s.Y+Math.Cos(s.Rot)*s.Size*.26;
                        ray(pr.X-Math.Sin(pr.Rot)*pr.Size*.26,pr.Y+Math.Cos(pr.Rot)*pr.Size*.26,x,y,.07,.30*s.Alpha);
                        ray(pr.X,pr.Y,x,y,.021,.88*s.Alpha);
                    }
                    tex("immortal-sword",s.X,s.Y,h:s.Size,rot:s.Rot,alpha:s.Alpha);
                }
                DrawSword(0);
                DrawSword(-1);
                DrawSword(1);
            }
        }else{
            tex("gold-glint",.32,-.43,w:.19,alpha:.85*Env(t,40,400,2400,2700),rot:t/1250);
            tex("magic-ribbon",0,-.27,w:1.30,rot:.11*Math.Sin(t/1150),alpha:.24*Env(t,650,1350,p.DurationMs-1500,p.DurationMs-450));
            for(int wave=0;wave<SpellKeyframeTiming.AttackWaveCount;wave++){
                double release=SpellKeyframeTiming.SwordWaveMs(wave,p.ReleaseStartMs);
                for(int stream=-1;stream<=1;stream++)
                for(int slot=0;slot<3;slot++){
                    var point=SwordImpactTarget(slot,stream,rangeScale);
                    double flash=0,hit=0,spread=0;
                    for(int i=slot;i<n;i+=3){
                        double age=t-release-(n-1-i)*p.ReleaseIntervalMs-p.ProjectileFlightMs;
                        if(age<0||age>640)continue;
                        flash=Math.Max(flash,Env(age,0,28,95,220));
                        hit=Math.Max(hit,Env(age,0,45,95,230));
                        spread=Math.Max(spread,Ramp(age,0,230));
                    }
                    if(flash<=.001&&hit<=.001)continue;
                    tex("gold-shockwave",point.X,point.Y,w:.16+.22*spread,h:.12+.17*spread,alpha:.14*hit);
                    tex("gold-glint",point.X,point.Y,w:.17,alpha:.95*flash);
                    spark(point.X,point.Y,.039,flash,true);
                    for(int k=0;k<5;k++){
                        double angle=Tau*(k/5d+.07*slot),radius=.035+.12*spread;
                        ray(point.X,point.Y,point.X+Math.Cos(angle)*radius,point.Y+Math.Sin(angle)*radius,.008,.72*hit);
                    }
                }
                tex("gold-glint",.32,-.43,w:.23,alpha:.82*Env(t-release,0,80,180,410),rot:t/1250);
            }
            if(!reduced){
                for(int i=0;i<22;i++){
                    double b=800+i*146,p0=(t-b)/1600;
                    if(p0<0||p0>1)continue;
                    double angle=Tau*Rand(i),rr=.25+.85*p0;
                    double x=rr*Math.Cos(angle)+(.4+1.2*Ramp(t,2500,4500))*p0,y=-.57+rr*.7*Math.Sin(angle);
                    spark(x,y,.011+.012*Rand(i+80),Math.Sin(Math.PI*p0)*.5,true);
                }
            }
        }
    }

    static void RenderZiXiao(bool isBack,double t,SpellDef p,bool reduced,TexFn tex,SparkFn spark){
        double x=p.StrikeOffsetH![0],y=p.StrikeOffsetH[1];
        double cloud=Env(t,400,1370,p.DurationMs-1150,p.DurationMs-200);
        double target=Env(t,550,1580,p.DurationMs-900,p.DurationMs-80);
        if(isBack){
            tex("gold-formation",0,.02,w:1.28,h:.44,alpha:.46*Env(t,0,750,p.DurationMs-1250,p.DurationMs-100));
            tex("sword-seal",x,y+.01,w:1.03+.14*Ramp(t,600,1800),h:.35,rot:reduced?0:t/9000*Tau,alpha:.74*target);
            tex("thunder-cloud",x,-1.79+.035*Math.Sin(t/690),w:1.6,scale:.78+.24*cloud,alpha:.86*cloud);
        }else{
            double sealGlow=Env(t,1100,1580,1980,2240);
            tex("gold-glint",.04,-.45,w:.18+.06*Ramp(t,1550,2060),alpha:.82*sealGlow,rot:t/900);
        }
        for(int wave=0;wave<SpellKeyframeTiming.AttackWaveCount;wave++){
            double age=t-SpellKeyframeTiming.ThunderStrikeMs(wave,p.StrikeAtMs);
            if(age<0||age>1060)continue;
            double strikeX=x+(wave==1?-.18:wave==2?.18:0);
            double bolt=Env(age,0,90,235,580),after=Ramp(age,0,1050);
            double shock=Env(age,90,180,420,1050);
            if(isBack){
                if(!reduced){
                    tex("thunder-bolt",strikeX+.02,-1.65,h:1.67,py:0,alpha:.94*bolt);
                    tex("thunder-bolt",strikeX-.22,-1.30,h:1.31,rot:-.12,py:0,alpha:.22*bolt);
                }else tex("gold-pillar",strikeX,-.84,h:1.58,alpha:.56*bolt);
                tex("ground-ripple",strikeX,y,w:.55+2.05*after,h:.16+.52*after,alpha:shock*.78);
            }else{
                tex("gold-glint",.36,-.48,w:.22,alpha:.78*Env(age,0,90,235,550),rot:-t/1100);
                tex("magic-ribbon",strikeX*.55,-.24,w:.95,alpha:.22*Env(age,0,150,450,900),rot:.08);
                tex("gold-glint",strikeX,y-.10,w:.36+.36*after,alpha:.80*Env(age,90,160,340,760));
                if(!reduced){
                    for(int i=0;i<28;i++){
                        double u=(age-(i%4)*65)/(730+260*Rand(i));
                        if(u<0||u>1)continue;
                        double angle=Tau*Rand(i+10+wave*23),r=(.14+.84*Rand(i+30))*u;
                        spark(strikeX+Math.Cos(angle)*r,y-.07-.42*Math.Sin(Math.PI*u)*Rand(i+55)+Math.Sin(angle)*r*.19,
                            .008+.016*Rand(i+25),.75*Math.Sin(Math.PI*u),i%3==0);
                    }
                }
            }
        }
    }

    static void RenderFaXiang(bool isBack,double t,SpellDef p,bool reduced,TexFn tex,SparkFn spark){
        double h=reduced?p.ReducedAvatarHeightH:p.AvatarHeightH;
        double show=Env(t,750,2480,5480,7150),glow=Env(t,0,1580,5660,7310);
        double lift=.025*Math.Sin(t/1150),peak=Env(t,2600,3450,5300,6550);
        if(isBack){
            tex("gold-pillar",0,-h*.48,h:h*.98,w:1.20,alpha:.18*glow);
            tex("celestial-halo",0,-h*.51-.24,w:2.31,rot:reduced?0:t/18000*Tau,alpha:.68*show);
            tex("sword-seal",0,-h*.46-.24,w:1.90,rot:reduced?0:-t/22000*Tau,alpha:.24*show);
            tex("divine-avatar",0,-.25-lift,h:h,px:p.AvatarAnchor![0]/720d,py:p.AvatarAnchor[1]/840d,
                scale:.94+.06*Ramp(t,750,2500),alpha:p.AvatarMaxOpacity*show);
            tex("gold-formation",0,.06,w:2.38,h:.68,alpha:.76*glow);
            tex("divine-lotus",0,.025,w:1.65+.18*peak,alpha:.66*Env(t,3600,4550,5750,7060));
        }else{
            tex("spirit-spiral",0,-.16,w:1.12,rot:.06*Math.Sin(t/880),alpha:.27*glow);
            tex("gold-glint",0,-.70,w:.19,alpha:.55*peak);
            if(!reduced){
                for(int i=0;i<p.DissolveParticles;i++){
                    double baseTime=5450+550*Rand(i+15),u=(t-baseTime)/(1100+400*Rand(i+42));
                    if(u<0||u>1)continue;
                    double yy=-.25-h*(.08+.67*Rand(i+8)),width=.69+.32*(1+yy/h),xx=(Rand(i+3)-.5)*width*2;
                    xx+=Math.Sign(xx==0?1:xx)*(.35+.65*Rand(i+19))*u;
                    yy-=u*(.14+.43*Rand(i+30));
                    spark(xx,yy,.008+.014*Rand(i+66),.70*Math.Sin(Math.PI*u),i%4!=0);
                }
                for(int i=0;i<18;i++){
                    double u=Fract(t/2400+Rand(i)),angle=Tau*Rand(i+21)+t/3200,r=.75+.40*Rand(i+4);
                    spark(r*Math.Cos(angle),-.08-1.6*u+r*.17*Math.Sin(angle),.010+.008*Rand(i+2),.42*Math.Sin(Math.PI*u)*glow,true);
                }
            }
        }
    }
}
#endif
