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
    readonly Image image=new(){Stretch=Stretch.Fill};
    readonly Canvas canvas=new(){Width=720,Height=840,ClipToBounds=true};
    readonly Viewbox box=new();
    SpriteClip? active;
    double start;
    public int FrameIndex{get;private set;}
    public void Restart(){active=null;}
#endif
    public void Draw(Pose pose,double seconds,bool lookLeft,bool silent){
        left=lookLeft;quiet=silent;last=seconds;
#if NET10_0_OR_GREATER
        if(Assets.Shared.Pack is SpritePack pack){
            if(active==null||current!=pose||!ReferenceEquals(owner,pack)||outfit!=(dress,sword)){
                active=pack.Resolve(pose,dress,sword);owner=pack;outfit=(dress,sword);start=seconds;
            }
            current=pose;
            FrameIndex=active.Index(seconds-start);
            var f=active.Frames[FrameIndex];
            if(!ReferenceEquals(image.Source,f.Image)){
                image.Width=f.Image.PixelWidth;image.Height=f.Image.PixelHeight;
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
