#if NET10_0_OR_GREATER
using System.Windows;
using System.Windows.Media;

namespace TienLinh;

// All coordinates are physical desktop pixels, or stage DIPs for preview.
internal sealed class VfxEngine
{
    internal readonly DrawingGroup Back=new(),Front=new();
    internal readonly record struct Sample(Point Foot,double Height,int Direction,double Angle=0);
    internal record struct Particle(FxLayer Layer,Sample Source,double Born,double FadeAt);
    readonly Particle[] pool=new Particle[32];
    readonly Dictionary<FxLayer,double> emitted=new();
    internal int Count {get;private set;}
    internal Particle First=>pool[0];
    internal readonly FlightRibbon Ribbon=new();
    Pose? previous;
    Sample last;
    double lastTime,started,due,ribbonEnd;
    VfxPack? loaded;
    public void Clear(){
        Ribbon.Clear();
        Count=0;previous=null;loaded=null;emitted.Clear();
        Back.Children.Clear();Front.Children.Clear();
    }
    public double Update(VfxPack? pack,Pose pose,double now,Sample sample,VfxOptions options,double progress=0,bool quiet=false,int realm=1){
        if(pack==null||!options.Enabled||options.Brightness<=0){
            if(previous!=null)Clear();
            return 500;
        }
        if(loaded!=pack){Clear();loaded=pack;}
        bool reduced=options.ReduceMotion||quiet;
        var q=pack.Quality[reduced?"low":options.Quality is "high" or "low"?options.Quality:"balanced"];
        if(previous!=pose||now<lastTime){
            for(int i=0;i<Count;i++)pool[i].FadeAt=Math.Min(pool[i].FadeAt,now);
            if(previous==Pose.Fly&&pose is Pose.Fall or Pose.Landing)ribbonEnd=now+350;
            else if(pose!=Pose.Landing)ribbonEnd=0;
            previous=pose;started=due=now;lastTime=now;last=sample;emitted.Clear();
        }
        bool followSword=pose==Pose.Fly&&!reduced&&options.Trail&&options.Density>0&&
            (sample.Foot-last.Foot).LengthSquared>=.25&&now-lastTime>=8;
        if(now<due&&!followSword)return due-now;
        var profile=pack.Profiles[pose.ToString()];
        double t=now-started;
        if(profile.Loop&&pose!=Pose.Magic)t%=profile.CycleMs;
        double interval=1000d/Math.Min(q.MaxFPS,reduced?12:pose==Pose.Idle?15:60);
        // Anchor deadlines to the start of the sequence. A late tick advances
        // to the next slot without shifting every subsequent frame.
        if(pose is Pose.Meditation or Pose.Sleep or Pose.Magic or Pose.Fly or Pose.Breakthrough){
            double age=now-started;
            double nextSlot=Math.Floor(age/interval+1e-9)+1;
            interval=nextSlot*interval-age;
        }
        due=now+interval;
        using var back=Back.Open();
        using var front=Front.Open();
        double density=Math.Clamp(options.Density,0,1);
        bool magicArtwork=SpellClarity.IsMagicPose(pose);
        double light=SpellClarity.ActionBrightness(pose,options.Brightness,q.AlphaMultiplier,reduced,progress);
        var sampling=magicArtwork?BitmapScalingMode.HighQuality:BitmapScalingMode.Unspecified;
        RenderOptions.SetBitmapScalingMode(Back,sampling);
        RenderOptions.SetBitmapScalingMode(Front,sampling);
        if(magicArtwork){
            // A bright ring should frame Thanh Y without whitening the face.
            var center=new Point(sample.Foot.X,sample.Foot.Y-.68*sample.Height);
            var mask=new RadialGradientBrush{
                MappingMode=BrushMappingMode.Absolute,Center=center,GradientOrigin=center,
                RadiusX=.35*sample.Height,RadiusY=.42*sample.Height
            };
            mask.GradientStops.Add(new(Colors.Transparent,0));
            mask.GradientStops.Add(new(Color.FromArgb(42,255,255,255),.40));
            mask.GradientStops.Add(new(Color.FromArgb(164,255,255,255),.72));
            mask.GradientStops.Add(new(Colors.White,1));
            mask.Freeze();
            front.PushOpacityMask(mask);
        }
        int limit=(int)Math.Ceiling(q.MaxTrailInstances*density);
        if(reduced||!options.Trail&&pose==Pose.Fly||density==0)Count=0;
        int alive=0;
        for(int i=0;i<Count&&alive<limit;i++){
            var p=pool[i];
            if(now-p.Born<p.Layer.LifetimeMs&&now-p.FadeAt<250)pool[alive++]=p;
        }
        Count=alive;
        Vector delta=sample.Foot-last.Foot;
        double dt=now-lastTime;
        bool straightVertical=delta.Length>=.5&&Math.Abs(delta.X)<Math.Abs(delta.Y)*.25;
        if(pose==Pose.Fly&&!reduced&&options.Trail&&density>0){
            if(!straightVertical)Ribbon.Track(now,sample,pack.Flight);
            else Ribbon.Clear();
            Ribbon.Paint(pack,back,now,light*density,q.MaxTrailInstances);
        }else if(pose is (Pose.Fall or Pose.Landing)&&now<ribbonEnd&&!reduced&&options.Trail){
            Ribbon.Paint(pack,back,now,light*density*Route.Ease(Math.Clamp((ribbonEnd-now)/350,0,1)),q.MaxTrailInstances);
        }else if(Ribbon.Count>0)Ribbon.Clear();
        int attached=0;
        foreach(var layer in profile.Layers){
            double phase=(t-layer.StartMs)/layer.DurationMs;
            if(phase<0||phase>=1)continue;
            if(layer.Mode=="worldTrail"){
                if(reduced||(pose==Pose.Fly&&(!options.Trail||straightVertical))||Count>=limit||dt<=0||dt>400||delta.Length<.5||
                   delta.Length*1000<layer.MinSpeedHPerSecond*sample.Height*dt||
                   emitted.TryGetValue(layer,out var birth)&&now-birth<layer.EmitIntervalMs/density)continue;
                int n=0;
                for(int i=0;i<Count;i++)if(pool[i].Layer==layer)n++;
                if(n>=layer.MaxInstances)continue;
                double angle=Math.Atan2(delta.Y,Math.Abs(delta.X))*180/Math.PI;
                var source=sample with {Angle=angle};
                pool[Count++]=new(layer,source,now,double.PositiveInfinity);
                emitted[layer]=now;
                continue;
            }
            if(layer.Texture.EndsWith("lightning",StringComparison.Ordinal)&&(!options.Lightning||reduced))continue;
            if(reduced&&layer.Texture.EndsWith("shockwave",StringComparison.Ordinal))continue;
            // Avoid popping layers in mid-cast when both spell waves overlap.
            if(pose==Pose.Magic){
                if(q.MaxAttachedLayers<=3&&layer.Priority>1)continue;
                if(q.MaxAttachedLayers==6&&layer.Texture=="ice-stars"&&layer.StartMs<2000)continue;
            }
            if(attached>=q.MaxAttachedLayers)continue;
            Draw(layer,sample,phase,layer.Particle?density:1);
            attached++;
        }
        for(int i=0;i<Count;i++){
            var p=pool[i];
            Draw(p.Layer,p.Source,(now-p.Born)/p.Layer.LifetimeMs,Math.Min(1,1-(now-p.FadeAt)/250));
        }
        if(pose==Pose.Magic&&!reduced&&density>0&&t<profile.CycleMs&&
           q.MaxAttachedLayers>=6&&pack.Images.TryGetValue("gold-glint",out var glint)){
            // Two rings of sparks outside the face, timed to the existing waves.
            double phase=(t-(t<3000?400:3010))/2600;
            if(phase>0&&phase<1){
                double pulse=Math.Sin(Math.PI*phase);
                int sparks=(int)Math.Ceiling(density*(q.MaxAttachedLayers>=8?16:9));
                for(int i=0;i<sparks;i++){
                    double angle=2*Math.PI*i/sparks+phase*(t<3000?2.6:-2.6);
                    double radius=sample.Height*(.43+.63*Route.Ease(phase));
                    double size=sample.Height*(.065+.06*Math.Pow(Math.Cos(angle*3+phase*5),2));
                    Point center=sample.Foot+new Vector(sample.Direction*radius*Math.Cos(angle),
                        -.36*sample.Height+.77*radius*Math.Sin(angle));
                    back.PushOpacity(.84*light*pulse);
                    back.DrawImage(glint,new Rect(center.X-size/2,center.Y-size/2,size,size));
                    back.Pop();
                }
            }
        }
        if(pose==Pose.SummonSword&&t<profile.CycleMs&&SpellPack.Shared is SpellPack sp&&sp.Images.TryGetValue("immortal-sword",out var swordImg))
            PaintSummonSword(back,front,swordImg,sample,t,light,reduced);
        if(pose==Pose.Breakthrough&&realm>1&&t<profile.CycleMs)
            RealmEffects.Paint(back,pack,realm,sample,t/profile.CycleMs,light,density,reduced,options.Lightning);
        if(magicArtwork)front.Pop();
        lastTime=now;last=sample;
        return interval;

        void PaintSummonSword(DrawingContext backDc,DrawingContext frontDc,System.Windows.Media.Imaging.BitmapSource swordImg,Sample s,double ms,double lgt,bool red){
            double Clamp01(double v)=>Math.Clamp(v,0,1);
            double Smooth(double v){v=Clamp01(v);return v*v*(3-2*v);}
            double Mix(double a,double b,double u)=>a+(b-a)*u;
            int count=red?1:3;
            double H=s.Height;
            int dir=s.Direction<0?-1:1;
            for(int i=0;i<count;i++){
                double born=460+i*120;
                double rel=1920+i*85;
                double flight=720;
                if(ms<born)continue;
                double uVis=Smooth((ms-born)/360);
                double phase=(ms-rel)/flight;
                if(phase>=1.08)continue;
                double xH,yH,rotRad,alpha=uVis*lgt,sizeH=Mix(0.28,0.44,uVis);
                if(phase<0){
                    // Orbit around character and synchronize angle with raised hand
                    double orbitT=Clamp01((ms-born)/(rel-born));
                    double a=-2.35+i*0.62+orbitT*1.35;
                    double r=0.68+0.08*Math.Sin(ms/260.0+i);
                    xH=0.05+r*Math.Cos(a);
                    yH=-0.52+r*0.78*Math.Sin(a);
                    rotRad=a+Math.PI/2;
                }else{
                    double u=Clamp01(phase);
                    double e=0.14*u+0.86*u*u;
                    double startA=-2.35+i*0.62+1.35;
                    double startR=0.68+0.08*Math.Sin(rel/260.0+i);
                    double sx=0.05+startR*Math.Cos(startA),sy=-0.52+startR*0.78*Math.Sin(startA);
                    double tx=2.45-i*0.18,ty=-0.47+(i-1)*0.16;
                    xH=Mix(sx,tx,e);
                    yH=Mix(sy,ty,Smooth(u))-0.05*Math.Sin(Math.PI*u);
                    rotRad=Math.PI/2;
                    alpha*=1-Smooth((u-0.68)/0.32);

                    // Tapered soft luminous trail behind launching sword
                    double prevU=Math.Max(0,u-0.22);
                    double pe=0.14*prevU+0.86*prevU*prevU;
                    double pxH=Mix(sx,tx,pe),pyH=Mix(sy,ty,Smooth(prevU))-0.05*Math.Sin(Math.PI*prevU);
                    Point p0=new(s.Foot.X+dir*pxH*H,s.Foot.Y+pyH*H);
                    Point p1=new(s.Foot.X+dir*xH*H,s.Foot.Y+yH*H);
                    Vector seg=p1-p0;
                    double len=seg.Length;
                    if(len>2&&alpha>0.01){
                        Vector n=new(-seg.Y/len,seg.X/len);
                        double w=0.055*H;
                        var grad=new LinearGradientBrush{MappingMode=BrushMappingMode.Absolute,StartPoint=p0,EndPoint=p1};
                        grad.GradientStops.Add(new GradientStop(Color.FromArgb(0,151,191,255),0));
                        grad.GradientStops.Add(new GradientStop(Color.FromArgb(140,168,216,255),0.6));
                        grad.GradientStops.Add(new GradientStop(Color.FromRgb(235,252,255),1));
                        grad.Freeze();
                        var geo=new StreamGeometry();
                        using(var gc=geo.Open()){
                            gc.BeginFigure(p0,true,true);
                            gc.LineTo(p1+n*(w*0.5),true,false);
                            gc.LineTo(p1-n*(w*0.5),true,false);
                        }
                        geo.Freeze();
                        frontDc.PushOpacity(alpha*0.85);
                        frontDc.DrawGeometry(grad,null,geo);
                        frontDc.Pop();
                    }
                }
                if(alpha<=0.005)continue;
                double swH=sizeH*H;
                double swW=swH*swordImg.PixelWidth/swordImg.PixelHeight;
                var m=Matrix.Identity;
                m.Rotate(rotRad*180/Math.PI);
                m.Scale(dir,1);
                m.Translate(s.Foot.X+dir*xH*H,s.Foot.Y+yH*H);
                var targetDc=phase>=0?frontDc:backDc;
                targetDc.PushOpacity(alpha);
                targetDc.PushTransform(new MatrixTransform(m));
                targetDc.DrawImage(swordImg,new Rect(-swW*0.5,-swH*0.5,swW,swH));
                targetDc.Pop();targetDc.Pop();
            }
        }

        void Draw(FxLayer l,Sample s,double phase,double fade){
            var keys=l.Keyframes;
            int j=1;
            while(j<keys.Length-1&&keys[j].T<phase)j++;
            var a=keys[j-1];var b=keys[j];
            double u=(phase-a.T)/(b.T-a.T);
            double Mix(double x,double y)=>x+(y-x)*u;
            double keyOpacity=Mix(a.Opacity,b.Opacity);
            double alpha=(magicArtwork?SpellClarity.Opacity(keyOpacity):keyOpacity)*light*fade;
            if(l.Texture is "divine-lotus" or "magic-shockwave")alpha*=.78;
            if(alpha<.002)return;
            var image=magicArtwork&&pack.MagicImages.TryGetValue(l.Texture,out var vivid)
                ?vivid:pack.Images[l.Texture];
            int d=l.MirrorWithFacing?s.Direction:1;
            double w=l.WidthH*s.Height*Mix(a.Scale,b.Scale)*(reduced?.85:1);
            double h=w*image.PixelHeight/image.PixelWidth;
            var m=Matrix.Identity;
            m.Rotate(s.Angle+(reduced?0:Mix(a.RotateDeg,b.RotateDeg)));
            m.Scale(d,1);
            m.Translate(s.Foot.X+d*s.Height*(l.OffsetH[0]+Mix(a.OffsetH[0],b.OffsetH[0])),
                        s.Foot.Y+s.Height*(l.OffsetH[1]+Mix(a.OffsetH[1],b.OffsetH[1])));
            var dc=l.Layer=="back"?back:front;
            dc.PushOpacity(alpha);
            dc.PushTransform(new MatrixTransform(m));
            dc.DrawImage(image,new Rect(-w*l.Pivot[0],-h*l.Pivot[1],w,h));
            dc.Pop();dc.Pop();
        }
    }
}
#endif
