#if NET10_0_OR_GREATER
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TienLinh;

// V2.8 is the approved transparent review at 24 FPS. Both layers retain the
// same foot anchor as the six live character frames, with no petals baked into the actor.
internal sealed class LianHua28Frames
{
    internal const int FrameCount = 132;
    internal const int FramesPerSecond = 24;
    const int FramesPerSheet = 20;
    const int Columns = 4;
    const int TileWidth = 440;
    const int BackHeight = 396;
    const int FrontHeight = 300;
    const double ReviewActorHeight = 469;
    // Review canvas is 1000 x 1000. Actor top=303, original sprite anchor=736/840.
    const double FootY = 303 + ReviewActorHeight * 736 / 840;
    static readonly Rect BackRect = new(-500/ReviewActorHeight,-FootY/ReviewActorHeight,
        1000/ReviewActorHeight,900/ReviewActorHeight);
    static readonly Rect FrontRect = new(-500/ReviewActorHeight,(320-FootY)/ReviewActorHeight,
        1000/ReviewActorHeight,680/ReviewActorHeight);
    readonly BitmapSource[] back = new BitmapSource[FrameCount];
    readonly BitmapSource[] front = new BitmapSource[FrameCount];

    internal static LianHua28Frames? Load(string spellsDirectory,Func<string,int,int,BitmapSource> readPng)
    {
        var directory = Path.Combine(spellsDirectory,"lianhua-v28");
        if(!Directory.Exists(directory)) return null; // Earlier locally installed asset packs.
        if(File.GetAttributes(directory).HasFlag(FileAttributes.ReparsePoint))
            throw new InvalidDataException("Liên Hoa V2.8: asset directory must be local.");

        var frames = new LianHua28Frames();
        LoadLayer(frames.back,"back",BackHeight);
        LoadLayer(frames.front,"front",FrontHeight);
        return frames;

        void LoadLayer(BitmapSource[] destination,string name,int height)
        {
            for(int first=0;first<FrameCount;first+=FramesPerSheet)
            {
                var file = Path.Combine(directory,$"{name}-{first/FramesPerSheet}.png");
                var sheet = readPng(file,Columns*TileWidth,FramesPerSheet/Columns*height);
                int count = Math.Min(FramesPerSheet,FrameCount-first);
                for(int i=0;i<count;i++)
                {
                    var frame = new CroppedBitmap(sheet,new Int32Rect(i%Columns*TileWidth,
                        i/Columns*height,TileWidth,height));
                    frame.Freeze();
                    destination[first+i] = frame;
                }
            }
        }
    }

    internal static int FrameAt(double elapsedMs,bool reduced)
    {
        int frame = Math.Clamp((int)Math.Floor(elapsedMs*FramesPerSecond/1000d),0,FrameCount-1);
        // Both layers are a single baked image. Dropping alternating frames
        // creates a visible 12 fps step, even with a smooth 30 fps cast clock.
        return frame;
    }

    internal BitmapSource Frame(bool isBack,int frame) => (isBack ? back : front)[frame];

    internal void Paint(DrawingContext dc,bool isBack,double elapsedMs,double opacity,bool reduced)
    {
        dc.PushOpacity(Math.Clamp(opacity,0,1));
        dc.DrawImage(Frame(isBack,FrameAt(elapsedMs,reduced)),isBack?BackRect:FrontRect);
        dc.Pop();
    }
}
#endif
