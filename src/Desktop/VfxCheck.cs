#if NET10_0_OR_GREATER
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Runtime.InteropServices;
namespace TienLinh;
public partial class Pet
{
    [DllImport("user32")] static extern nint WindowFromPoint(System.Drawing.Point point);
    async Task CheckEffects(){
        // Loading the sprite pack and the VFX pack are independent background jobs.
        // Start the one-shot cast only when both have been published on this dispatcher.
        async Task WaitFor(string step,Func<bool> ready,int timeout){
            long start=Environment.TickCount64;
            while(!ready()){
                if(Environment.TickCount64-start>=timeout)
                    throw new InvalidOperationException($"{step}: pose={pose}, visible={IsVisible}, sprites={Assets.Shared.Pack?.Count}, textures={VfxPack.Shared?.Images.Count}, back={below?.IsVisible}, front={above?.IsVisible}, reason={reason}");
                await Task.Delay(20);
            }
        }
        paused=true;
        await WaitFor("VFX readiness",()=>Assets.Shared.Pack!=null&&VfxPack.Shared!=null,15000);
        if(VfxPack.Shared!.Images.Count!=30)throw new InvalidDataException("VFX load");
        x=work.Left+work.Width*.5-W/2;y=work.Top+work.Height*.45-H/2;Place();
        Select(Pose.Magic,CastSeconds);
        // Observe actual Magic frames, including the expanding shockwave, not stale windows.
        await WaitFor("Magic render",()=>pose==Pose.Magic&&fx.Front.Bounds.Width>H&&fx.Back.Bounds.Width>H&&
            above?.IsVisible==true&&below?.IsVisible==true&&
            !Native.Bounds(above.Handle).IsEmpty&&!Native.Bounds(below.Handle).IsEmpty,3500);
        if(Native.GetWindow(handle,3)!=above!.Handle||Native.GetWindow(below!.Handle,3)!=handle)
            throw new InvalidOperationException("Overlay order");
        var bounds=Native.Bounds(above.Handle);
        var hit=WindowFromPoint(new(bounds.Left+bounds.Width/5,bounds.Top+bounds.Height/2));
        if(hit==above.Handle||hit==below!.Handle)throw new InvalidOperationException("VFX hit");
        long before=p.Total;
        OpenPreview();
        await Task.Delay(350);
        await viewer!.CaptureChecks();
        if(p.Total!=before)throw new InvalidOperationException("Preview time");
        viewer.Close();
        using(var signal=new EventWaitHandle(true,EventResetMode.ManualReset,SignalName)){
            await WaitFor("Standalone preview start",()=>reason=="Xem trước",4000);
            await Task.Delay(1100);
            if(p.Total!=before||reason!="Xem trước")throw new InvalidOperationException("Standalone preview");
        }
        paused=false;
        Select(Pose.Idle,4);
        await Task.Delay(600);
    }
}
public sealed partial class AnimationPreview
{
    internal async Task CaptureChecks(){
        playing=false;clock.Stop();
        foreach(var pose in Enum.GetValues<Pose>()){
            action.SelectedItem=pose;
            stage.Background=(int)pose%2==0?Brushes.MidnightBlue:Brushes.White;
            left.IsChecked=(int)pose%2==1;
            Reset();
            var profile=VfxPack.Shared!.Profiles[pose.ToString()];
            int end=pose switch{Pose.Breakthrough=>6160,Pose.Magic=>4250,Pose.Fly=>2700,_=>profile.CycleMs/2};
            for(int i=0;i<=end;i+=50){time=i*.001;Render();}
            actor.Draw(pose,time,left.IsChecked==true,false);
            await Task.Delay(65);
            stage.UpdateLayout();
            var bitmap=new RenderTargetBitmap((int)stage.ActualWidth,(int)stage.ActualHeight,96,96,PixelFormats.Pbgra32);
            var snapshot=new DrawingVisual();
            using(var dc=snapshot.RenderOpen()){
                dc.DrawRectangle(new VisualBrush(stage){Stretch=Stretch.Fill},null,new Rect(stage.RenderSize));
            }
            bitmap.Render(snapshot);
            var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
            using var file=File.Create(Path.Combine(Program.Folder,pose+".png"));png.Save(file);
        }
    }
}
#endif
