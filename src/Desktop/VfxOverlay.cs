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
    internal void Paint(DrawingGroup scene,nint pet,bool above,bool top,Rect viewport,bool fixedViewport=false){
        var bounds=fixedViewport?viewport:scene.Bounds;
        if(bounds.IsEmpty||bounds.Width>8192||bounds.Height>8192){if(IsVisible)Hide();return;}
        bool casting=!viewport.IsEmpty;
        if(casting&&!fixedViewport)bounds.Union(viewport);
        if(Topmost!=top)Topmost=top;
        if(!IsVisible)Show();
        var prev=above?Native.GetWindow(pet,3):pet;
        bool ordered=above?prev==Handle:Native.GetWindow(Handle,3)==pet;
        int x=(int)Math.Floor(bounds.Left)-3,y=(int)Math.Floor(bounds.Top)-3;
        int w=((int)Math.Ceiling(bounds.Width)+70)/64*64,h=((int)Math.Ceiling(bounds.Height)+70)/64*64;
        // Keep the current surface while the entire drawing still fits.
        var existing=Native.Bounds(Handle);
        if(ordered&&existing.Width>=w-64&&existing.Height>=h-64&&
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
    readonly SpellEngine spellFx=new();
    VfxOverlay? below,above;
    double fxDue;
    void StopEffects(){
        fxDue=0;
        if(below?.IsVisible==true)below.Hide();
        if(above?.IsVisible==true)above.Hide();
        fx.Clear();
        spellFx.Clear();
    }
    double Effects(long now){
        if(!p.Effects.Enabled||Assets.Shared.Pack==null){
            if(fxDue!=0)StopEffects();
            return 500;
        }
        var foot=new Point(Math.Round(x)+W/2,Math.Round(y)+H*736/840);
        if(activeSpell is SpellId spell&&SpellPack.Shared is SpellPack sp&&sp.Spells.TryGetValue(spell.ToString(),out var def)){
            bool reduced=p.Effects.ReduceMotion||p.Effects.AutoReduce&&immersive;
            double opacity=Math.Clamp(p.Effects.Brightness,0,1);
            double swordRangeScale=spell==SpellId.WanJian?
                SpellViewport.SwordRangeScale(flip?foot.X-work.Left:work.Right-foot.X,H):1;
            if(spellFx.Render(sp,spell,spellClock.ElapsedMs,foot,H,flip?-1:1,opacity,reduced,!IsVisible,swordRangeScale)){
                var b=def.BoundsH;
                double x1=flip?-b[2]:b[0],x2=flip?-b[0]:b[2];
                var area=new Rect(foot.X+x1*H,foot.Y+b[1]*H,(x2-x1)*H,(b[3]-b[1])*H);
                bool fixedViewport=SpellViewport.TryGet(sp,spell,foot,H,flip?-1:1,out var spellRear,out var spellFront,swordRangeScale);
                (below??=new()).Paint(spellFx.Back,handle,false,Topmost,fixedViewport?spellRear:area,fixedViewport);
                (above??=new()).Paint(spellFx.Front,handle,true,Topmost,fixedViewport?spellFront:area,fixedViewport);
            }else{
                StopEffects();
            }
            return reduced?1000d/30:1000d/60;
        }
        if(VfxPack.Shared==null){
            if(fxDue!=0)StopEffects();
            return 500;
        }
        if(now<fxDue&&pose!=Pose.Fly)return fxDue-now;
        var stage=Stage.At(p.Total);
        double start=Stage.All[stage.Index].Hours*3600000d;
        bool suppressTrail=swordTrip&&(elapsed<SwordPath.Mount+0.18||duration-elapsed<SwordPath.Dismount+0.22);
        var fxOpts=suppressTrail&&p.Effects.Trail?new VfxOptions{
            Enabled=p.Effects.Enabled,Quality=p.Effects.Quality,Brightness=p.Effects.Brightness,
            Density=p.Effects.Density,Trail=false,Lightning=p.Effects.Lightning,
            ReduceMotion=p.Effects.ReduceMotion,AutoReduce=p.Effects.AutoReduce
        }:p.Effects;
        double wait=fx.Update(VfxPack.Shared,pose,now,new(foot,H,flip?-1:1),fxOpts,
            stage.Goal==0?1:(p.Total-start)/(stage.Goal-start),p.Quiet||p.Effects.AutoReduce&&immersive,
            replayingRealm?replayRealm:stage.Index);
        fxDue=now+wait;
        // Keep the HWND origins fixed across both waves. Moving a layered window
        // before WPF repaints its contents can displace the previous frame.
        var rear=Rect.Empty;
        var front=Rect.Empty;
        if(pose==Pose.Fly||swordTrip){
            rear=new Rect(work.Left,work.Top,work.Width,work.Height);
        }
        if(pose==Pose.Magic){
            rear=new Rect(foot.X-2*H,foot.Y-2.4*H,4*H,4*H);
            front=new Rect(foot.X-1.6*H,foot.Y-1.2*H,3.2*H,2.3*H);
        }
        if(pose==Pose.Meditation){
            rear=new Rect(foot.X-1.35*H,foot.Y-1.55*H,2.7*H,2.05*H);
            front=new Rect(foot.X-1.15*H,foot.Y-1.35*H,2.3*H,1.75*H);
        }
        if(pose==Pose.Breakthrough){
            // Reserve the full rotating halo and orbit for the entire sequence.
            rear=new Rect(foot.X-1.68*H,foot.Y-2.1*H,3.36*H,3.36*H);
            front=new Rect(foot.X-.85*H,foot.Y-1.25*H,1.7*H,1.55*H);
        }
        (below??=new()).Paint(fx.Back,handle,false,Topmost,rear);
        (above??=new()).Paint(fx.Front,handle,true,Topmost,front);
        return wait;
    }
}
#endif
