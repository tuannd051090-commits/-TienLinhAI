#if NET10_0_OR_GREATER
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace TienLinh;

public sealed partial class AnimationPreview
{
    // Only called by --preview --smoke, in an isolated directory.
    internal async Task VerifyAsync(){
        string root=Assets.Shared.Root;
        if(root!=Path.Combine(Program.Folder,"fixture"))throw new InvalidOperationException();
        var example=Path.Combine(Assets.Locate(),"animations.example.json");
        var starter=Path.Combine(Assets.Locate(),"animations.starter.json");
        var path=Path.Combine(root,"animations.json");
        void Fixture(string name,int width,int height){
            var file=Path.Combine(root,name);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            byte[] pixels=new byte[width*height*4];
            pixels[0]=255;pixels[3]=255;
            var src=BitmapSource.Create(width,height,96,96,PixelFormats.Bgra32,null,pixels,width*4);
            var encoder=new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(src));
            using var stream=File.Create(file);encoder.Save(stream);
        }
        async Task WaitFor(Func<bool> condition){
            for(int i=0;i<80;i++){await Task.Delay(100);if(condition())return;}
            throw new InvalidOperationException(Assets.Shared.Status);
        }
        Fixture("sprites/idle_000.png",720,840);
        Fixture("sheets/walk.png",2880,1680);
        Fixture("atlases/emotes.png",1140,780);
        File.Copy(starter,path);
        await WaitFor(()=>Assets.Shared.Pack?.Count==1);
        File.Copy(example,path,true);
        await WaitFor(()=>Assets.Shared.Pack?.Count==3);
        action.SelectedItem=Pose.Walk;
        left.IsChecked=true;
        await WaitFor(()=>actor.FrameIndex>0);
        action.SelectedItem=Pose.Happy;
        await WaitFor(()=>actor.FrameIndex==1);
        var previousPack=Assets.Shared.Pack;
        File.WriteAllText(path,"{");
        await WaitFor(()=>Assets.Shared.Status.StartsWith("Giữ"));
        if(!ReferenceEquals(previousPack,Assets.Shared.Pack))throw new InvalidDataException();
        File.Delete(path);
        await WaitFor(()=>Assets.Shared.Pack==null);
        File.WriteAllText(Path.Combine(Program.Folder,"preview.txt"),"PASS starter + example + Walk + Happy + invalid reload + fallback");
        Close();
    }
}
#endif
