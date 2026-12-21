#if NET10_0_OR_GREATER
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace TienLinh;

internal sealed class VfxOverlay:Window
{
    sealed class Surface:FrameworkElement
    {
        internal DrawingGroup? Scene;
        internal int X,Y;
        protected override void OnRender(DrawingContext dc){
            var dpi=VisualTreeHelper.GetDpi(this);
            dc.PushTransform(new MatrixTransform(1/dpi.DpiScaleX,0,0,1/dpi.DpiScaleY,-X/dpi.DpiScaleX,-Y/dpi.DpiScaleY));
            dc.DrawDrawing(Scene);
            dc.Pop();
        }
    }
    readonly Surface canvas=new();
    internal nint Handle;
    internal VfxOverlay(){
        WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
        AllowsTransparency=true;Background=Brushes.Transparent;
        ShowActivated=false;ShowInTaskbar=false;IsHitTestVisible=false;
        Width=Height=1;Content=canvas;
        SourceInitialized+=(_,_)=>Native.Style(Handle=new WindowInteropHelper(this).Handle,true);
    }
    internal void Paint(DrawingGroup scene,nint pet,bool above,bool top,bool casting){
        var bounds=scene.Bounds;
        if(bounds.IsEmpty||bounds.Width>8192||bounds.Height>8192){if(IsVisible)Hide();return;}
        if(Topmost!=top)Topmost=top;
        if(!IsVisible)Show();
        var prev=above?Native.GetWindow(pet,3):pet;
        bool ordered=above?prev==Handle:Native.GetWindow(Handle,3)==pet;
        int x=(int)Math.Floor(bounds.Left)-3,y=(int)Math.Floor(bounds.Top)-3;
        int w=((int)Math.Ceiling(bounds.Width)+70)/64*64,h=((int)Math.Ceiling(bounds.Height)+70)/64*64;
        // Leave room for the expanding spell to avoid reallocating the layered
        // window for each small change in the transformed image bounds.
        if(casting){w+=96;h+=96;}
        // Keep the current surface while the entire drawing still fits.
        var existing=Native.Bounds(Handle);
        if(ordered&&(casting||existing.Width<=w+128&&existing.Height<=h+128)&&
           existing.Left<=bounds.Left-1&&existing.Right>=bounds.Right+1&&
           existing.Top<=bounds.Top-1&&existing.Bottom>=bounds.Bottom+1){
            x=existing.X;y=existing.Y;
        }else{
            x-=(w-(int)bounds.Width-6)/2;
            y-=(h-(int)bounds.Height-6)/2;
            Pet.SetWindowPos(Handle,prev,x,y,w,h,16|512|(ordered?4:0));
        }
        // WPF already observes mutations to the retained DrawingGroup.
        if(canvas.X!=x||canvas.Y!=y||canvas.Scene!=scene){
            canvas.X=x;canvas.Y=y;canvas.Scene=scene;canvas.InvalidateVisual();
        }
    }
}
public partial class Pet
{
    readonly VfxEngine fx=new();
    VfxOverlay? below,above;
    double fxDue;
    void StopEffects(){
        fxDue=0;
        if(below?.IsVisible==true)below.Hide();
        if(above?.IsVisible==true)above.Hide();
        fx.Clear();
    }
    double Effects(long now){
        if(!p.Effects.Enabled||Assets.Shared.Pack==null||VfxPack.Shared==null){
            if(fxDue!=0)StopEffects();
            return 500;
        }
        if(now<fxDue&&pose!=Pose.Fly)return fxDue-now;
        var stage=Stage.At(p.Total);
        double start=Stage.All[stage.Index].Hours*3600000d;
        var foot=pose==Pose.Fly?new Point(x+W/2,y+H*736/840):new Point((int)x+W/2,(int)y+H*736/840);
        double wait=fx.Update(VfxPack.Shared,pose,now,new(foot,H,flip?-1:1),p.Effects,
            stage.Goal==0?1:(p.Total-start)/(stage.Goal-start),p.Quiet||p.Effects.AutoReduce&&immersive,
            replayingRealm?replayRealm:stage.Index);
        fxDue=now+wait;
        (below??=new()).Paint(fx.Back,handle,false,Topmost,pose==Pose.Magic);
        (above??=new()).Paint(fx.Front,handle,true,Topmost,pose==Pose.Magic);
        return wait;
    }
}
#endif
