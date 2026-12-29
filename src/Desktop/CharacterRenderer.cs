using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.IO;

namespace TienLinh;

public enum Pose { Idle,Blink,Walk,Run,Jump,Fall,Landing,Fly,Sit,Climb,Meditation,Sleep,Magic,Happy,Angry,Sad,Thinking,Talking,Dragged,Working,Celebration,Error,Breakthrough,RunBell,ReadCalendar,WriteNotes,CastHandSeal,SummonSword,ReadBook,WaveHello,PeekWindow }

public interface ICharacterRenderer
{
    FrameworkElement View { get; }
    Design Design { get; }
    void Equip(int dress,int sword);
    void Draw(Pose pose,double seconds,bool left,bool quiet);
    double DrawLive(Pose pose,double seconds,bool left,bool quiet);
}

public sealed class CharacterRenderer:ContentControl,ICharacterRenderer
{
    readonly Fairy fallback=new();
    public FrameworkElement View=>this;
    public Design Design=>fallback.Design;
    int dress,sword;
    Pose current;
    double last;
    bool left,quiet;
    public CharacterRenderer(){
        HorizontalContentAlignment=HorizontalAlignment.Stretch;
        VerticalContentAlignment=VerticalAlignment.Stretch;
#if NET10_0_OR_GREATER
        canvas.Children.Add(outgoing);
        canvas.Children.Add(image);
        canvas.Children.Add(castBlend);
        canvas.Children.Add(regalia.Charm);
        Canvas.SetLeft(regalia.Charm,535);
        var tg=new TransformGroup();
        tg.Children.Add(poseScale);
        tg.Children.Add(poseRotate);
        image.RenderTransform=tg;
        box.Child=canvas;
        Content=box;
        Loaded+=(_,_)=>{Assets.Shared.Changed+=Refresh;Refresh();};
        Unloaded+=(_,_)=>Assets.Shared.Changed-=Refresh;
#else
        Content=fallback;
#endif
    }
    void Refresh()=>Draw(current,last,left,quiet);
    public void Equip(int dress,int sword){
        this.dress=dress;this.sword=sword;
        fallback.Equip(dress,sword);
#if NET10_0_OR_GREATER
        regalia.Equip(dress,sword,Design.colors);
#endif
        Refresh();
    }
#if NET10_0_OR_GREATER
    readonly Regalia regalia=new();
    readonly Image outgoing=new(){Stretch=Stretch.Fill,Opacity=0,IsHitTestVisible=false};
    readonly ScaleTransform poseScale=new(1,1,360,736);
    readonly RotateTransform poseRotate=new(0,360,736);
    bool swordLanding;
    void BlendFlight(Pose from,Pose to,bool castFrame=false,bool enabled=true){
        if(!enabled||!castFrame||image.Source==null){
            outgoing.BeginAnimation(OpacityProperty,null);image.BeginAnimation(OpacityProperty,null);
            image.Opacity=1;outgoing.Source=null;
            AnimateScaleTransition(from,to,enabled&&!castFrame);
            return;
        }
        outgoing.Width=image.Width;outgoing.Height=image.Height;
        Canvas.SetLeft(outgoing,Canvas.GetLeft(image));Canvas.SetTop(outgoing,Canvas.GetTop(image));
        outgoing.Source=image.Source;
        // Keep the opaque center stable while the hand and petals change.
        var fade=TimeSpan.FromMilliseconds(160);
        var release=new System.Windows.Media.Animation.DoubleAnimationUsingKeyFrames();
        release.KeyFrames.Add(new System.Windows.Media.Animation.DiscreteDoubleKeyFrame(1,TimeSpan.Zero));
        release.KeyFrames.Add(new System.Windows.Media.Animation.DiscreteDoubleKeyFrame(1,TimeSpan.FromMilliseconds(85)));
        release.KeyFrames.Add(new System.Windows.Media.Animation.LinearDoubleKeyFrame(0,TimeSpan.FromMilliseconds(245)));
        outgoing.BeginAnimation(OpacityProperty,release);
        image.BeginAnimation(OpacityProperty,new System.Windows.Media.Animation.DoubleAnimation(0,1,fade));
    }
    void AnimateScaleTransition(Pose from,Pose to,bool enabled){
        if(!enabled){
            poseScale.BeginAnimation(ScaleTransform.ScaleXProperty,null);
            poseScale.BeginAnimation(ScaleTransform.ScaleYProperty,null);
            poseScale.ScaleX=1;poseScale.ScaleY=1;
            return;
        }
        double sx=1,sy=1,ms=0;
        if(from==Pose.Jump&&to==Pose.Fly){sx=1.08;sy=1.10;ms=260;}
        else if(from==Pose.Fly&&to is Pose.Landing or Pose.Sit or Pose.Idle or Pose.Happy or Pose.Meditation){sx=0.86;sy=0.84;ms=380;}
        else if(from==Pose.Fall&&to==Pose.Landing){sx=1.05;sy=0.92;ms=130;}
        if(ms<=0){
            poseScale.BeginAnimation(ScaleTransform.ScaleXProperty,null);
            poseScale.BeginAnimation(ScaleTransform.ScaleYProperty,null);
            poseScale.ScaleX=1;poseScale.ScaleY=1;
            return;
        }
        var ease=new System.Windows.Media.Animation.CubicEase{EasingMode=System.Windows.Media.Animation.EasingMode.EaseOut};
        var dur=new Duration(TimeSpan.FromMilliseconds(ms));
        poseScale.BeginAnimation(ScaleTransform.ScaleXProperty,new System.Windows.Media.Animation.DoubleAnimation(sx,1,dur){EasingFunction=ease});
        poseScale.BeginAnimation(ScaleTransform.ScaleYProperty,new System.Windows.Media.Animation.DoubleAnimation(sy,1,dur){EasingFunction=ease});
    }
    readonly Image image=new(){Stretch=Stretch.Fill};
    readonly Canvas canvas=new(){Width=720,Height=840,ClipToBounds=true};
    readonly Viewbox box=new();
    SpriteClip? active;
    System.Windows.Media.Imaging.BitmapSource? spellPose;
    int? pinnedFrame;
    double start;
    public int FrameIndex{get;private set;}
    readonly Image castBlend=new(){Stretch=Stretch.Fill,IsHitTestVisible=false};
    SpellBeat? castBeat;
    System.Windows.Media.Imaging.BitmapSource? meditation;
    public void Restart(){active=null;SetSpellPose(null);pinnedFrame=null;}
    internal void SetSpellPose(System.Windows.Media.Imaging.BitmapSource? poseImage){
        if(castBeat!=null){
            image.Opacity=1;
            castBlend.Source=null;
            castBeat=null;
            meditation=null;
        }
        spellPose=poseImage;
    }
    internal void SetCast(SpellId id,SpellPack pack,SpellDef def,double ms){
        spellPose=null;
        var beat=SpellKeyframeTiming.Sample(id.ToString(),ms,def.DurationMs);
        castBeat=beat;
        meditation=id==SpellId.FaXiang?pack.PoseImages[def.Pose]:null;
        pinnedFrame=beat.Return>0 && meditation!=null?0:beat.Frame;
    }
    internal void SetPinnedFrame(int? frameIndex)=>pinnedFrame=frameIndex;
#endif
    public void Draw(Pose pose,double seconds,bool lookLeft,bool silent)=>
        RenderFrame(pose,seconds,lookLeft,silent,false);
    public double DrawLive(Pose pose,double seconds,bool left,bool quiet){
        RenderFrame(pose,seconds,left,quiet,true);
#if NET10_0_OR_GREATER
        if(spellPose!=null)return pose==Pose.Working&&!quiet?35:75;
        if(active!=null&&pose==Pose.Magic){
            double phase=Math.Max(0,seconds-start)*active.Fps;
            return Math.Clamp((1-phase%1)*1000/active.Fps,1,500);
        }
        if(active!=null)return playback.DelayMs(seconds,active.Frames.Length,active.Loop);
#endif
        return pose is Pose.Magic or Pose.Breakthrough or Pose.Landing or Pose.Happy?30:75;
    }
    readonly Playback playback=new();
    void RenderFrame(Pose pose,double seconds,bool lookLeft,bool silent,bool live){
        bool lastFacing=left;left=lookLeft;quiet=silent;last=seconds;
#if NET10_0_OR_GREATER
        if(current!=pose){
            var mode=pose==Pose.CastHandSeal?BitmapScalingMode.HighQuality:BitmapScalingMode.Unspecified;
            RenderOptions.SetBitmapScalingMode(image,mode);
        }
        Canvas.SetTop(regalia.Charm,350+(silent?0:18*Math.Sin(seconds*2)));
        if(spellPose!=null){
            outgoing.BeginAnimation(OpacityProperty,null);image.BeginAnimation(OpacityProperty,null);
            image.Opacity=1;outgoing.Source=null;
            poseScale.BeginAnimation(ScaleTransform.ScaleXProperty,null);
            poseScale.BeginAnimation(ScaleTransform.ScaleYProperty,null);
            if(live&&pose==Pose.Working&&!silent){
                double bob=Math.Sin(seconds*7.2);
                double breathe=Math.Sin(seconds*4.5);
                poseScale.ScaleX=1-0.01*breathe;
                poseScale.ScaleY=1+0.018*breathe;
                poseRotate.Angle=2.1*bob;
                Canvas.SetLeft(image,bob*2.5);
                Canvas.SetTop(image,Math.Abs(bob)*-5.0);
            }else{
                poseScale.ScaleX=1;poseScale.ScaleY=1;
                poseRotate.Angle=0;
                Canvas.SetLeft(image,0);Canvas.SetTop(image,0);
            }
            image.Width=720;image.Height=840;
            image.Source=regalia.Apply(spellPose);
            canvas.RenderTransform=lookLeft?mirror:Transform.Identity;
            ApplyAmbientVisuals(pose,silent);
            if(Content!=box)Content=box;
            return;
        }
        poseRotate.Angle=0;
        if(Assets.Shared.Pack is SpritePack pack){
            bool restart=active==null||current!=pose||!ReferenceEquals(owner,pack)||outfit!=(dress,sword);
            if(restart){
                if(current!=pose){
                    bool nextSwordLanding=current is Pose.Fly or Pose.Fall&&pose==Pose.Landing&&live&&!silent;
                    if(nextSwordLanding)swordLanding=true;
                    BlendFlight(current,pose,enabled:live&&!silent&&lookLeft==lastFacing);
                    swordLanding=nextSwordLanding;
                }
                active=pack.Resolve(pose,dress,sword);owner=pack;outfit=(dress,sword);start=seconds;
                playback.Reset(seconds,swordLanding?7:active.Fps);
            }
            current=pose;
            if(active==null)return;
            // Keep the sword and the rider aligned while the route and trail move independently.
            FrameIndex=pinnedFrame is int pin?Math.Clamp(pin,0,active.Frames.Length-1):
                live&&pose==Pose.Fall?Math.Min(1,active.Frames.Length-1):live&&pose==Pose.Fly?0:
                live&&pose!=Pose.Magic?playback.Advance(seconds,swordLanding?7:active.Fps,active.Frames.Length,active.Loop):active.Index(seconds-start);
            var f=active.Frames[FrameIndex];
            var styled=regalia.Apply(f.Image);
            if(!ReferenceEquals(image.Source,styled)){
                if(live&&!restart&&pose==Pose.Magic&&!silent)BlendFlight(pose,pose,true);
                image.Width=f.Width;image.Height=f.Height;
                poseScale.CenterX=f.AnchorX;poseScale.CenterY=f.AnchorY;
                Canvas.SetLeft(image,360-f.AnchorX);Canvas.SetTop(image,736-f.AnchorY);
                image.Source=styled;
            }
            if(castBeat is SpellBeat beat){
                image.Opacity=meditation!=null?1-beat.Meditation+beat.Return:1-beat.Return;
                castBlend.Opacity=meditation!=null?beat.Meditation*(1-beat.Return):beat.Return;
                if(castBlend.Opacity==0)castBlend.Source=null;
                else if(meditation!=null){
                    castBlend.Source=regalia.Apply(meditation);
                    castBlend.Width=720;castBlend.Height=840;
                    Canvas.SetLeft(castBlend,0);Canvas.SetTop(castBlend,-30.55*beat.Meditation);
                }else{
                    var idle=active.Frames[0];
                    castBlend.Source=regalia.Apply(idle.Image);
                    castBlend.Width=idle.Width;castBlend.Height=idle.Height;
                    Canvas.SetLeft(castBlend,360-idle.AnchorX);Canvas.SetTop(castBlend,736-idle.AnchorY);
                }
            }
            canvas.RenderTransform=active.Mirror(left)?mirror:Transform.Identity;
            ApplyAmbientVisuals(pose,silent);
            if(Content!=box)Content=box;
            return;
        }
        owner=null;active=null;image.Source=null;
        current=pose;
        if(Directory.Exists(Assets.Locate())){
            if(Content!=box)Content=box;
            return;
        }
#endif
        current=pose;
        if(Content!=fallback)Content=fallback;
        fallback.Draw(pose,seconds,left,quiet);
    }
#if NET10_0_OR_GREATER
    SpritePack? owner;
    (int,int) outfit;
    readonly ScaleTransform mirror=new(-1,1,360,0);
    readonly DropShadowEffect ambientEffect=new(){RenderingBias=RenderingBias.Performance};
    Pose? effectPose;
    bool effectQuiet;
    void ApplyAmbientVisuals(Pose pose,bool silent){
        if(effectPose==pose&&effectQuiet==silent)return;
        effectPose=pose;effectQuiet=silent;
        // Skip expensive software Gaussian DropShadowEffect when no hardware GPU acceleration is available (Tier < 2)
        if(silent||(RenderCapability.Tier>>16)<2||pose is Pose.Fly or Pose.Jump or Pose.Fall or Pose.Landing or Pose.Walk or Pose.Run or Pose.RunBell or Pose.Dragged){
            image.Effect=null;
            return;
        }
        switch(pose){
            case Pose.Meditation:
            case Pose.Working:
            case Pose.WriteNotes:
                ambientEffect.Color=Color.FromRgb(94,234,212);
                ambientEffect.ShadowDepth=0;ambientEffect.BlurRadius=22;ambientEffect.Opacity=0.45;
                break;
            case Pose.Happy:
            case Pose.Celebration:
            case Pose.Breakthrough:
            case Pose.Magic:
            case Pose.CastHandSeal:
            case Pose.SummonSword:
                ambientEffect.Color=Color.FromRgb(253,224,71);
                ambientEffect.ShadowDepth=0;ambientEffect.BlurRadius=24;ambientEffect.Opacity=0.55;
                break;
            case Pose.RunBell:
            case Pose.ReadCalendar:
                ambientEffect.Color=Color.FromRgb(196,181,253);
                ambientEffect.ShadowDepth=0;ambientEffect.BlurRadius=16;ambientEffect.Opacity=0.35;
                break;
            case Pose.Angry:
                ambientEffect.Color=Color.FromRgb(248,113,113);
                ambientEffect.ShadowDepth=0;ambientEffect.BlurRadius=18;ambientEffect.Opacity=0.40;
                break;
            default:
                ambientEffect.Color=Colors.Black;
                ambientEffect.ShadowDepth=6;ambientEffect.Direction=270;ambientEffect.BlurRadius=12;ambientEffect.Opacity=0.25;
                break;
        }
        if(!ReferenceEquals(image.Effect,ambientEffect))image.Effect=ambientEffect;
    }
#endif
}
