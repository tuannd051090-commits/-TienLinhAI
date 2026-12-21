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
            if(previous==Pose.Fly&&pose==Pose.Fall)ribbonEnd=now+350;
            else if(pose!=Pose.Landing)ribbonEnd=0;
            previous=pose;started=due=now;lastTime=now;last=sample;emitted.Clear();
        }
        bool followSword=pose==Pose.Fly&&!reduced&&options.Trail&&options.Density>0&&
            (sample.Foot-last.Foot).LengthSquared>=.25&&now-lastTime>=15;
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
        double light=q.AlphaMultiplier*Math.Clamp(options.Brightness,0,1)*(reduced?.65:1);
        if(pose==Pose.Meditation)light*=.62+.38*Math.Clamp(progress,0,1);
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
        if(pose==Pose.Fly&&!reduced&&options.Trail&&density>0){
            Ribbon.Track(now,sample);
            Ribbon.Paint(back,now,light*density,q.MaxTrailInstances);
        }else if(pose is (Pose.Fall or Pose.Landing)&&now<ribbonEnd&&!reduced&&options.Trail){
            Ribbon.Paint(back,now,light*density*Route.Ease(Math.Clamp((ribbonEnd-now)/350,0,1)),q.MaxTrailInstances);
        }else if(Ribbon.Count>0)Ribbon.Clear();
        int attached=0;
        foreach(var layer in profile.Layers){
            double phase=(t-layer.StartMs)/layer.DurationMs;
            if(phase<0||phase>=1)continue;
            if(layer.Mode=="worldTrail"){
                if(pose==Pose.Fly&&layer.Texture is "sword-ribbon" or "sword-comet")continue;
                if(reduced||!options.Trail&&pose==Pose.Fly||Count>=limit||dt<=0||dt>400||delta.Length<.5||
                   delta.Length*1000<layer.MinSpeedHPerSecond*sample.Height*dt||
                   emitted.TryGetValue(layer,out var birth)&&now-birth<layer.EmitIntervalMs/density)continue;
                int n=0;
                for(int i=0;i<Count;i++)if(pool[i].Layer==layer)n++;
                if(n>=layer.MaxInstances)continue;
                double angle=Math.Atan2(delta.Y,Math.Abs(delta.X))*180/Math.PI;
                var source=sample with {Angle=angle};
                if(pose==Pose.Fly&&Ribbon.Count>0){
                    // Cancel the horizontal offset from the original profile. Anchor
                    // the particle at a recorded point, even on steep ascents.
                    var point=Ribbon.Behind(.24*sample.Height);
                    var offset=new Vector(layer.OffsetH[0]*sample.Direction,layer.OffsetH[1])*sample.Height;
                    source=source with {Foot=point-offset};
                }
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
        if(pose==Pose.Breakthrough&&realm>1&&t<profile.CycleMs)
            RealmEffects.Paint(back,pack,realm,sample,t/profile.CycleMs,light,density,reduced,options.Lightning);
        lastTime=now;last=sample;
        return interval;

        void Draw(FxLayer l,Sample s,double phase,double fade){
            var keys=l.Keyframes;
            int j=1;
            while(j<keys.Length-1&&keys[j].T<phase)j++;
            var a=keys[j-1];var b=keys[j];
            double u=(phase-a.T)/(b.T-a.T);
            double Mix(double x,double y)=>x+(y-x)*u;
            double alpha=Mix(a.Opacity,b.Opacity)*light*fade;
            if(l.Texture is "divine-lotus" or "magic-shockwave")alpha*=.78;
            if(alpha<.002)return;
            var image=pack.Images[l.Texture];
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
