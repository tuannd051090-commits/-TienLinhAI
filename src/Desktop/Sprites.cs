#if NET10_0_OR_GREATER
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Buffers.Binary;

namespace TienLinh;

public record SpriteFrame(BitmapSource Image,int AnchorX,int AnchorY,int Width,int Height);
public record SpriteClip(SpriteFrame[] Frames,double Fps,bool Loop,bool FacesLeft)
{
    public int Index(double seconds){
        double frame=Math.Floor(Math.Max(0,seconds)*Fps);
        return (int)(Loop?frame%Frames.Length:Math.Min(frame,Frames.Length-1));
    }
    public bool Mirror(bool lookLeft)=>FacesLeft!=lookLeft;
}

public sealed class SpritePack
{
    readonly record struct FrameSpec(string File,int X,int Y,int Width,int Height,int AnchorX,int AnchorY,int Scale);
    readonly record struct ClipSpec(FrameSpec[] Frames,double Fps,bool Loop,bool FacesLeft);
    readonly Dictionary<string,ClipSpec> specs=new();
    readonly Dictionary<string,SpriteClip> clips=new();
    readonly Dictionary<string,BitmapSource> sources=new();
    readonly LinkedList<string> cacheOrder=new();
    readonly object gate=new();
    const int MaxCachedClips=10;
    readonly int divisor;
    SpritePack(int divisor){this.divisor=divisor;}
    long pixels;
    public int Count=>specs.Count;
    public string KeyOf(SpriteClip clip){
        lock(gate)return clips.First(pair=>ReferenceEquals(pair.Value,clip)).Key;
    }
    public SpriteClip Resolve(Pose pose,int dress,int sword){
        foreach(var key in new[]{pose+"@"+dress+"-"+sword,pose.ToString(),"Idle@"+dress+"-"+sword,"Idle"})
            if(specs.ContainsKey(key))return Materialize(key);
        throw new InvalidDataException("Thiếu Idle");
    }
    SpriteClip Materialize(string key){
        lock(gate){
            if(clips.TryGetValue(key,out var existing)){
                TouchCache(key);
                return existing;
            }
            var spec=specs[key];
            var frames=new SpriteFrame[spec.Frames.Length];
            for(int i=0;i<frames.Length;i++){
                var f=spec.Frames[i];
                var img=DecodeSource(f.File,f.Scale);
                frames[i]=Crop(img,f.X,f.Y,f.Width,f.Height,(f.AnchorX,f.AnchorY),f.Scale);
            }
            var clip=new SpriteClip(frames,spec.Fps,spec.Loop,spec.FacesLeft);
            clips[key]=clip;
            TouchCache(key);
            EvictCacheIfNeeded();
            return clip;
        }
    }
    void TouchCache(string key){
        if(key.StartsWith("Idle",StringComparison.Ordinal))return;
        cacheOrder.Remove(key);
        cacheOrder.AddLast(key);
    }
    void EvictCacheIfNeeded(){
        while(cacheOrder.Count>MaxCachedClips){
            var oldest=cacheOrder.First!.Value;
            cacheOrder.RemoveFirst();
            clips.Remove(oldest);
        }
        // Keep only source bitmaps referenced by currently cached clips.
        var needed=new HashSet<string>();
        foreach(var k in clips.Keys)
            foreach(var f in specs[k].Frames)needed.Add(f.File+"#"+f.Scale);
        foreach(var srcKey in sources.Keys.Where(k=>!needed.Contains(k)).ToArray())
            sources.Remove(srcKey);
    }
    static void Check(bool ok,string error){
        if(!ok)throw new InvalidDataException(error);
    }
    static void Only(JsonElement item,params string[] keys){
        var used=new HashSet<string>();
        foreach(var pair in item.EnumerateObject())
            Check(used.Add(pair.Name)&&keys.Contains(pair.Name),"Trường lạ hoặc lặp: "+pair.Name);
    }
    static int Number(JsonElement item,string key,int min,int max){
        int value=item.GetProperty(key).GetInt32();
        Check(value>=min&&value<=max,key+" ngoài giới hạn");
        return value;
    }
    static (int,int) Anchor(JsonElement item,int width,int height){
        var a=item.GetProperty("anchor");
        Check(a.GetArrayLength()==2,"anchor cần hai tọa độ");
        int x=a[0].GetInt32(),y=a[1].GetInt32();
        Check(x>=0&&y>=0&&x<=width&&y<=height,"anchor ngoài khung");
        return(x,y);
    }
    static void Regular(string path){
        Check(!File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint),"Không dùng liên kết: "+path);
    }
    readonly Dictionary<string,(int Width,int Height)> headerCache=new();
    string rootDir="";
    (int Width,int Height) ValidateHeader(string root,JsonElement item,int scale=1){
        string file=item.GetProperty("file").GetString()??"";
        Check(Regex.IsMatch(file,@"\A(?:sprites|sheets|atlases)/[a-z0-9][a-z0-9_-]{0,79}\.png\z"),"Đường dẫn PNG không hợp lệ: "+file);
        string key=file+"#"+scale;
        if(headerCache.TryGetValue(key,out var cached))return cached;
        string path=Path.Combine(root,file);
        Regular(Path.GetDirectoryName(path)!);Regular(path);
        using var stream=File.OpenRead(path);
        Check(stream.Length<=32*1024*1024,"PNG vượt 32 MiB");
        Span<byte> header=stackalloc byte[26];
        stream.ReadExactly(header);
        int w=BinaryPrimitives.ReadInt32BigEndian(header[16..]),h=BinaryPrimitives.ReadInt32BigEndian(header[20..]);
        Check(header[..8].SequenceEqual(new byte[]{137,80,78,71,13,10,26,10})&&header[24]==8&&header[25]==6,
            "Cần PNG RGBA 8 bit: "+file);
        Check(w is >0 and <=4096 && h is >0 and <=4096 && (pixels+=(long)w*h)<=128000000,"Quá giới hạn pixel: "+file);
        if(scale>1)Check(w%scale==0&&h%scale==0,"Lưới PNG không chia hết");
        headerCache[key]=(w,h);
        return (w,h);
    }
    BitmapSource DecodeSource(string file,int scale=1){
        string key=file+"#"+scale;
        if(sources.TryGetValue(key,out var existing))return existing;
        string path=Path.Combine(rootDir,file);
        Regular(Path.GetDirectoryName(path)!);Regular(path);
        using var stream=File.OpenRead(path);
        var (w,h)=headerCache[key];
        if(scale>1){
            // Decode whole integral grids at display resolution on demand.
            var reduced=new BitmapImage();
            reduced.BeginInit();
            reduced.CacheOption=BitmapCacheOption.OnLoad;
            reduced.CreateOptions=BitmapCreateOptions.IgnoreColorProfile;
            reduced.StreamSource=stream;
            reduced.DecodePixelWidth=w/scale;
            reduced.DecodePixelHeight=h/scale;
            reduced.EndInit();
            reduced.Freeze();
            sources.Add(key,reduced);
            return reduced;
        }
        var decoder=new PngBitmapDecoder(stream,BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.OnLoad);
        var image=decoder.Frames[0];
        Check(image.PixelWidth==w&&image.PixelHeight==h,"Sai kích thước: "+file);
        image.Freeze();sources.Add(key,image);
        return image;
    }
    static SpriteFrame Crop(BitmapSource image,int x,int y,int w,int h,(int X,int Y) pivot,int scale=1){
        Check(x+w<=image.PixelWidth*scale&&y+h<=image.PixelHeight*scale,"Vùng cắt vượt PNG");
        Check(pivot.X<=360 && w-pivot.X<=360 && pivot.Y<=736 && h-pivot.Y<=104,"Khung vượt canvas 720 × 840 sau khi căn neo");
        var crop=new CroppedBitmap(image,new Int32Rect(x/scale,y/scale,w/scale,h/scale));
        crop.Freeze();
        return new(crop,pivot.X,pivot.Y,w,h);
    }
    static void ValidateBounds(int imgW,int imgH,int x,int y,int w,int h,(int X,int Y) pivot){
        Check(x+w<=imgW&&y+h<=imgH,"Vùng cắt vượt PNG");
        Check(pivot.X<=360 && w-pivot.X<=360 && pivot.Y<=736 && h-pivot.Y<=104,"Khung vượt canvas 720 × 840 sau khi căn neo");
    }
    ClipSpec Parse(string root,JsonElement item){
        Only(item,"fps","loop","facing","frameCount","sheet","frames");
        double fps=item.GetProperty("fps").GetDouble();
        string? facing=item.GetProperty("facing").GetString();
        Check(fps>=1&&fps<=60&&facing is "left" or "right","fps hoặc facing không hợp lệ");
        bool loop=item.GetProperty("loop").GetBoolean();
        int count=Number(item,"frameCount",1,240);
        var frames=new List<FrameSpec>();
        bool grid=item.TryGetProperty("sheet",out var sheet);
        Check(grid!=item.TryGetProperty("frames",out var list),"Chọn đúng một trong sheet hoặc frames");
        if(grid){
            Only(sheet,"file","columns","width","height","anchor");
            int cols=Number(sheet,"columns",1,240),w=Number(sheet,"width",1,720),h=Number(sheet,"height",1,840);
            var anchor=Anchor(sheet,w,h);
            int scale=w==720&&h==840?divisor:1;
            var (imgW,imgH)=ValidateHeader(root,sheet,scale);
            Check(imgW==cols*w && imgH==((count+cols-1)/cols)*h,"Kích thước sheet không khớp lưới");
            string file=sheet.GetProperty("file").GetString()!;
            for(int i=0;i<count;i++){
                int x=i%cols*w,y=i/cols*h;
                ValidateBounds(imgW,imgH,x,y,w,h,anchor);
                frames.Add(new(file,x,y,w,h,anchor.Item1,anchor.Item2,scale));
            }
        }else{
            Check(list.GetArrayLength()==count,"frameCount không khớp frames");
            foreach(var frame in list.EnumerateArray()){
                Only(frame,"file","x","y","width","height","anchor");
                int w=Number(frame,"width",1,720),h=Number(frame,"height",1,840);
                var (imgW,imgH)=ValidateHeader(root,frame);
                int x=Number(frame,"x",0,4095),y=Number(frame,"y",0,4095);
                var anchor=Anchor(frame,w,h);
                ValidateBounds(imgW,imgH,x,y,w,h,anchor);
                frames.Add(new(frame.GetProperty("file").GetString()!,x,y,w,h,anchor.Item1,anchor.Item2,1));
            }
        }
        return new(frames.ToArray(),fps,loop,facing=="left");
    }
    public static SpritePack Load(string root,int divisor=1){
        if(divisor is not (1 or 2 or 3))throw new ArgumentOutOfRangeException(nameof(divisor));
        var path=Path.Combine(root,"animations.json");
        Regular(root);Regular(path);
        using var input=File.OpenRead(path);
        Check(input.Length<=1048576,"animations.json vượt 1 MiB");
        using var doc=JsonDocument.Parse(input);
        var obj=doc.RootElement;
        Only(obj,"version","animations");
        Number(obj,"version",1,1);
        var pack=new SpritePack(divisor){rootDir=root};
        foreach(var pair in obj.GetProperty("animations").EnumerateObject()){
            var pose=pair.Name.Split('@')[0];
            Check(Enum.GetNames<Pose>().Contains(pose)&&Regex.IsMatch(pair.Name,@"\A[A-Za-z]+(@[0-3]-[0-3])?\z")&&!pack.specs.ContainsKey(pair.Name),"Tên hoạt ảnh sai hoặc lặp: "+pair.Name);
            try{pack.specs.Add(pair.Name,pack.Parse(root,pair.Value));}
            catch(Exception e){throw new InvalidDataException(pair.Name+" • "+e.Message,e);}
        }
        Check(pack.specs.ContainsKey("Idle"),"Thiếu Idle");
        pack.Materialize("Idle");
        return pack;
    }
}
#endif
