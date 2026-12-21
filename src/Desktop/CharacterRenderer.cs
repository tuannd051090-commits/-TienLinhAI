using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.IO;

namespace TienLinh;

public enum Pose { Idle,Blink,Walk,Run,Jump,Fall,Landing,Fly,Sit,Climb,Meditation,Sleep,Magic,Happy,Angry,Sad,Thinking,Talking,Dragged,Working,Celebration,Error,Breakthrough }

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
        Content=fallback;
#if NET10_0_OR_GREATER
        canvas.Children.Add(outgoing);
        canvas.Children.Add(image);
        box.Child=canvas;
        Loaded+=(_,_)=>{Assets.Shared.Changed+=Refresh;Refresh();};
        Unloaded+=(_,_)=>Assets.Shared.Changed-=Refresh;
#endif
    }
    void Refresh()=>Draw(current,last,left,quiet);
    public void Equip(int dress,int sword){
        this.dress=dress;this.sword=sword;
        fallback.Equip(dress,sword);
        Refresh();
    }
#if NET10_0_OR_GREATER
    readonly Image outgoing=new(){Stretch=Stretch.Fill,Opacity=0,IsHitTestVisible=false};
    bool swordLanding;
    void BlendFlight(Pose from,Pose to,bool castFrame=false,bool enabled=true){
        bool blend=(swordLanding&&from==Pose.Landing&&to is Pose.Landing or Pose.Idle or Pose.Sit or Pose.Happy)||castFrame||(from,to) is (Pose.Walk or Pose.Run,Pose.Jump or Pose.Landing) or
            (Pose.Idle or Pose.Sit,Pose.Walk or Pose.Run or Pose.Jump) or
            (Pose.Walk,Pose.Run) or (Pose.Run,Pose.Walk) or (Pose.Jump,Pose.Fly) or (Pose.Fly,Pose.Fall) or (Pose.Fall,Pose.Landing);
        if(!enabled||!blend||image.Source==null){
            outgoing.BeginAnimation(OpacityProperty,null);image.BeginAnimation(OpacityProperty,null);
            outgoing.Source=null;return;
        }
        outgoing.Width=image.Width;outgoing.Height=image.Height;
        Canvas.SetLeft(outgoing,Canvas.GetLeft(image));Canvas.SetTop(outgoing,Canvas.GetTop(image));
        outgoing.Source=image.Source;
        if(castFrame){
            // Keep the opaque center stable while the hand and petals change.
            var fade=TimeSpan.FromMilliseconds(160);

            var release=new System.Windows.Media.Animation.DoubleAnimationUsingKeyFrames();
            release.KeyFrames.Add(new System.Windows.Media.Animation.DiscreteDoubleKeyFrame(1,TimeSpan.Zero));
            release.KeyFrames.Add(new System.Windows.Media.Animation.DiscreteDoubleKeyFrame(1,TimeSpan.FromMilliseconds(85)));
            release.KeyFrames.Add(new System.Windows.Media.Animation.LinearDoubleKeyFrame(0,TimeSpan.FromMilliseconds(245)));
            outgoing.BeginAnimation(OpacityProperty,release);
            image.BeginAnimation(OpacityProperty,new System.Windows.Media.Animation.DoubleAnimation(0,1,fade));
            return;
        }
        var span=new Duration(TimeSpan.FromMilliseconds(to is Pose.Fly or Pose.Fall?145:swordLanding?90:to==Pose.Landing?55:85));
        outgoing.BeginAnimation(OpacityProperty,new System.Windows.Media.Animation.DoubleAnimation(1,0,span));
        image.BeginAnimation(OpacityProperty,new System.Windows.Media.Animation.DoubleAnimation(0,1,span));
    }
    readonly Image image=new(){Stretch=Stretch.Fill};
    readonly Canvas canvas=new(){Width=720,Height=840,ClipToBounds=true};
    readonly Viewbox box=new();
    SpriteClip? active;
    double start;
    public int FrameIndex{get;private set;}
    public void Restart(){active=null;}
#endif
    public void Draw(Pose pose,double seconds,bool lookLeft,bool silent)=>
        RenderFrame(pose,seconds,lookLeft,silent,false);
    public double DrawLive(Pose pose,double seconds,bool left,bool quiet){
        RenderFrame(pose,seconds,left,quiet,true);
#if NET10_0_OR_GREATER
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
        if(Assets.Shared.Pack is SpritePack pack){
            bool restart=active==null||current!=pose||!ReferenceEquals(owner,pack)||outfit!=(dress,sword);
            if(restart){
                if(current!=pose){
                    BlendFlight(current,pose,enabled:live&&!silent&&lookLeft==lastFacing);
                    swordLanding=current==Pose.Fall&&pose==Pose.Landing&&live&&!silent;
                }
                active=pack.Resolve(pose,dress,sword);owner=pack;outfit=(dress,sword);start=seconds;
                playback.Reset(seconds,swordLanding?10:active.Fps);
            }
            current=pose;
            if(active==null)return;
            // Keep the sword and the rider aligned while the route and trail move independently.
            FrameIndex=live&&pose==Pose.Fall?Math.Min(1,active.Frames.Length-1):live&&pose==Pose.Fly?0:
                live&&pose!=Pose.Magic?playback.Advance(seconds,swordLanding?10:active.Fps,active.Frames.Length,active.Loop):active.Index(seconds-start);
            var f=active.Frames[FrameIndex];
            if(!ReferenceEquals(image.Source,f.Image)){
                if(!restart&&swordLanding)BlendFlight(pose,pose);
                if(live&&!restart&&pose==Pose.Magic&&!silent)BlendFlight(pose,pose,true);
                image.Width=f.Width;image.Height=f.Height;
                Canvas.SetLeft(image,360-f.AnchorX);Canvas.SetTop(image,736-f.AnchorY);
                image.Source=f.Image;
            }
            canvas.RenderTransform=active.Mirror(left)?mirror:Transform.Identity;
            if(Content!=box)Content=box;
            return;
        }
        owner=null;active=null;image.Source=null;
#endif
        current=pose;
        if(Content!=fallback)Content=fallback;
        fallback.Draw(pose,seconds,left,quiet);
    }
#if NET10_0_OR_GREATER
    SpritePack? owner;
    (int,int) outfit;
    readonly ScaleTransform mirror=new(-1,1,360,0);
#endif
}
