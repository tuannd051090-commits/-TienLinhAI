#if NET10_0_OR_GREATER
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TienLinh;

// V15 uses the transparent art from the approved preview. The flight sprite is
// sampled in its own axial coordinates; position is computed separately every draw.
internal sealed class LiuHuo15Frames
{
    internal const int FlightCount=104,ImpactCount=44,AuraCount=240;
    internal const int FlightFps=60,AuraFps=50;
    internal const double FlightMs=1080;
    const double ReviewHeight=136;
    const double ReviewRadius=17;
    static readonly Rect FlightRect=new(-372/ReviewHeight,-60/ReviewHeight,450/ReviewHeight,120/ReviewHeight);
    static readonly Rect ImpactRect=new(-140/ReviewHeight,-125/ReviewHeight,280/ReviewHeight,200/ReviewHeight);
    static readonly Rect AuraRect=new(-100/ReviewHeight,-170/ReviewHeight,200/ReviewHeight,195/ReviewHeight);

    readonly BitmapSource[][] flights;
    readonly BitmapSource[] impacts,auraBack,auraFront;
    LiuHuo15Frames(BitmapSource[][] flights,BitmapSource[] impacts,BitmapSource[] auraBack,BitmapSource[] auraFront)
    {
        this.flights=flights;this.impacts=impacts;this.auraBack=auraBack;this.auraFront=auraFront;
    }

    internal static LiuHuo15Frames? Load(string spellsDirectory,Func<string,int,int,BitmapSource> readPng)
    {
        var directory=Path.Combine(spellsDirectory,"liuhuo-v15");
        if(!Directory.Exists(directory))return null;
        if(File.GetAttributes(directory).HasFlag(FileAttributes.ReparsePoint))
            throw new InvalidDataException("Liệt Hỏa V15: asset directory must be local.");
        return new LiuHuo15Frames(
            new[]{ReadLayer("flight-a",FlightCount,540,144,3,12),ReadLayer("flight-b",FlightCount,540,144,3,12)},
            ReadLayer("impact",ImpactCount,336,240,6,8),
            ReadLayer("aura-back",AuraCount,240,234,8,8),
            ReadLayer("aura-front",AuraCount,240,234,8,8));

        BitmapSource[] ReadLayer(string name,int count,int width,int height,int columns,int rows)
        {
            int perSheet=columns*rows;
            var frames=new BitmapSource[count];
            for(int first=0;first<count;first+=perSheet){
                var file=Path.Combine(directory,$"{name}-{first/perSheet}.png");
                var sheet=readPng(file,columns*width,rows*height);
                for(int i=0;i<Math.Min(perSheet,count-first);i++){
                    var frame=new CroppedBitmap(sheet,new Int32Rect(i%columns*width,i/columns*height,width,height));
                    frame.Freeze();
                    frames[first+i]=frame;
                }
            }
            return frames;
        }
    }

    internal static int FlightFrameAt(double ageMs,bool reduced)
    {
        int frame=Math.Clamp((int)Math.Floor(ageMs*FlightFps/1000),0,FlightCount-1);
        // The rock vanishes at the real impact, even between two sampled images.
        if(ageMs>=FlightMs)frame=Math.Max(frame,(int)Math.Ceiling(FlightMs*FlightFps/1000));
        if(reduced){
            frame-=frame%2;
            if(ageMs>=FlightMs)frame=Math.Max(frame,66);
        }
        return frame;
    }

    internal static int AuraFrameAt(double elapsedMs,bool reduced)
    {
        int frame=Math.Clamp((int)Math.Floor(elapsedMs*AuraFps/1000),0,AuraCount-1);
        return reduced?frame-frame%2:frame;
    }

    internal static double AuraTimeAt(double elapsedMs)
    {
        double first=SpellKeyframeTiming.FireWaveMs(0);
        double last=SpellKeyframeTiming.FireWaveMs(SpellKeyframeTiming.AttackWaveCount-1);
        if(elapsedMs<=first)return 1920*Math.Clamp(elapsedMs/first,0,1);
        if(elapsedMs<last){
            // Maintain the same flames between releases without replaying
            // the ignition and hand-seal portion of the approved aura.
            double phase=(elapsedMs-first)%SpellKeyframeTiming.FireWavePeriodMs/SpellKeyframeTiming.FireWavePeriodMs;
            return 1920+720*Math.Sin(Math.PI*phase);
        }
        return 1920+2880*Math.Clamp((elapsedMs-last)/(SpellKeyframeTiming.FireDurationMs-last),0,1);
    }

    internal static Point Position(double target,double ageMs) =>
        SpellEngine.FireballPosition(target,Math.Clamp(ageMs/FlightMs,0,1));

    internal BitmapSource FlightFrame(int variant,int frame)=>flights[variant][frame];
    internal BitmapSource ImpactFrame(int frame)=>impacts[frame];
    internal BitmapSource AuraFrame(bool back,int frame)=>(back?auraBack:auraFront)[frame];

    static double Random(int seed)
    {
        double value=Math.Sin((seed+1)*127.1+91.13)*43758.5453;
        return value-Math.Floor(value);
    }
    static double Smooth(double t){t=Math.Clamp(t,0,1);return t*t*(3-2*t);}
    static Rect Scale(Rect rect,double amount)=>new(rect.X*amount,rect.Y*amount,rect.Width*amount,rect.Height*amount);

    internal void Paint(DrawingContext dc,bool isBack,double elapsedMs,double opacity,bool reduced,double[] bounds)
    {
        dc.PushOpacity(Math.Clamp(opacity,0,1));
        dc.PushClip(new RectangleGeometry(new Rect(bounds[0],bounds[1],bounds[2]-bounds[0],bounds[3]-bounds[1])));
        if(isBack){
            double fade=Smooth(elapsedMs/140)*(1-Smooth((elapsedMs-(SpellKeyframeTiming.FireDurationMs-270))/270));
            dc.PushOpacity(fade);
            const int lanes=7;
            int waves=SpellKeyframeTiming.AttackWaveCount;
            for(int wave=0;wave<waves;wave++){
                for(int i=0;i<lanes;i++){
                    int lane=(3*i+wave*2)%lanes;
                    double target=.48+.54*lane;
                    double age=elapsedMs-SpellKeyframeTiming.FireLaunchMs(wave,i);
                    if(age<0)continue;
                    int seed=lane+wave*7;
                    if(age<1720){
                        var position=Position(target,age);
                        double size=(.095+.052*Random(seed))*ReviewHeight/ReviewRadius;
                        dc.PushTransform(new TranslateTransform(position.X,position.Y));
                        dc.PushTransform(new RotateTransform(45));
                        dc.DrawImage(FlightFrame(seed%2,FlightFrameAt(age,reduced)),Scale(FlightRect,size));
                        dc.Pop();
                        dc.Pop();
                    }
                    double sinceHit=age-FlightMs;
                    if(sinceHit>=0&&sinceHit<720){
                        int frame=Math.Min(ImpactCount-1,(int)Math.Floor(sinceHit*FlightFps/1000));
                        if(reduced)frame-=frame%2;
                        dc.PushTransform(new TranslateTransform(target,0));
                        dc.DrawImage(ImpactFrame(frame),Scale(ImpactRect,.86+.21*Random(lane)));
                        dc.Pop();
                    }
                }
            }
            dc.Pop();
        }
        double auraTime=AuraTimeAt(elapsedMs);
        dc.DrawImage(AuraFrame(isBack,AuraFrameAt(auraTime,reduced)),AuraRect);
        dc.Pop();
        dc.Pop();
    }
}
#endif
