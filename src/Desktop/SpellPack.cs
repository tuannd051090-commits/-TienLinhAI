#if NET10_0_OR_GREATER
using System.IO;
using System.Text.Json;
using System.Windows.Media.Imaging;

namespace TienLinh;

internal record SpellFile(string File,int Width,int Height);
internal record SpellPoseInfo(string File,int Width,int Height,int[] Anchor,string Facing);
internal record SpellDefaults(bool AllowAutoCast,int GlobalCooldownMs,bool ReducedMotion,int MaxParticles,bool ClickThrough,bool ClearOnHide);
internal record SpellDef(
    string Name,
    string Description,
    int DurationMs,
    string Pose,
    string RequiredRealmSuggested,
    double[] BoundsH,
    int SwordCount=13,
    int ReducedSwordCount=7,
    int ReleaseStartMs=2570,
    int ReleaseIntervalMs=95,
    int ProjectileFlightMs=840,
    double ProjectileRangeH=2.95,
    double[]? StrikeOffsetH=null,
    int StrikeAtMs=2060,
    bool ReducedMotionNoLightning=false,
    double AvatarHeightH=3.2,
    double ReducedAvatarHeightH=2.3,
    double AvatarMaxOpacity=0.65,
    int DissolveParticles=64,
    int[]? AvatarAnchor=null
);

internal sealed record SpellPack(
    int SchemaVersion,
    string Renderer,
    Dictionary<string,SpellFile> Textures,
    Dictionary<string,SpellPoseInfo> Poses,
    SpellDefaults Defaults,
    Dictionary<string,SpellDef> Spells)
{
    internal readonly Dictionary<string,BitmapSource> Images=new();
    internal readonly Dictionary<string,BitmapSource> PoseImages=new();
    internal static SpellPack? Shared {get;private set;}
    static int generation;

    internal static async Task Reload(){
        int request=++generation;
        try{
            var pack=await Task.Run(()=>Load(Assets.Shared.Root));
            if(request==generation)Shared=pack;
        }catch(Exception e){Program.Log(e);}
    }

    internal static SpellPack Load(string root){
        var dir=Path.Combine(root,"spells");
        static void Check(bool valid){if(!valid)throw new InvalidDataException("Spells V1.1");}
        static void Local(string path)=>Check(!File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint));
        Local(dir);Local(Path.Combine(dir,"textures"));Local(Path.Combine(dir,"poses"));
        var json=Path.Combine(dir,"spells.json");
        Local(json);Check(new FileInfo(json).Length<1024*1024);
        var pack=JsonSerializer.Deserialize<SpellPack>(File.ReadAllBytes(json),JsonSerializerOptions.Web)!;
        Check(pack.SchemaVersion==1&&pack.Renderer=="spellEngineV1");
        Check(pack.Textures.Count is >0 and <=32&&pack.Poses.Count is >0 and <=8);

        static BitmapSource ReadPng(string path,int expectedW,int expectedH){
            Local(path);
            using var stream=File.OpenRead(path);
            Check(stream.Length<=16000000);
            var png=new PngBitmapDecoder(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.None);
            var frame=png.Frames[0];
            Check(png.Frames.Count==1&&frame.PixelWidth==expectedW&&frame.PixelHeight==expectedH);
            var image=new CachedBitmap(frame,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
            image.Freeze();
            return image;
        }

        long pixels=0;
        foreach(var (id,f) in pack.Textures){
            Check(id.Length>0&&id.All(c=>char.IsAsciiLetterOrDigit(c)||c=='-')&&f.File==$"textures/{id}.png");
            Check(f.Width is >0 and <=2048&&f.Height is >0 and <=2048&&(pixels+=(long)f.Width*f.Height)<=24000000);
            pack.Images.Add(id,ReadPng(Path.Combine(dir,f.File),f.Width,f.Height));
        }
        // Individual regions in the 1254 px transparent art sheet, excluding adjacent glows.
        var sheet=pack.Images["arts-v2"];
        void Slice(string name,int x,int y,int width,int height){
            var image=new CroppedBitmap(sheet,new System.Windows.Int32Rect(x,y,width,height));
            image.Freeze();
            pack.Images.Add(name,image);
        }
        Slice("frost",75,0,300,406);
        Slice("snow",424,0,399,416);
        Slice("meteor",833,0,421,410);
        Slice("bell",15,411,382,413);
        Slice("galaxy",425,424,399,392);
        Slice("lotus",832,449,418,341);
        Slice("stream",0,832,411,422);
        Slice("impact",428,837,398,403);
        Slice("jade",834,831,420,423);
        foreach(var (id,p) in pack.Poses){
            Check(id.Length>0&&id.All(c=>char.IsAsciiLetterOrDigit(c)||c=='-')&&p.File==$"poses/{id}.png");
            Check(p.Width==720&&p.Height==840&&p.Anchor.Length==2&&p.Anchor[0]==360&&p.Anchor[1]==736&&p.Facing=="right");
            pack.PoseImages.Add(id,ReadPng(Path.Combine(dir,p.File),p.Width,p.Height));
        }
        foreach(var key in Enum.GetNames<SpellId>()){
            Check(pack.Spells.TryGetValue(key,out var s));
            Check(s!.DurationMs is >0 and <=20000&&pack.PoseImages.ContainsKey(s.Pose)&&s.BoundsH.Length==4);
        }
        var fx=pack.Spells["FaXiang"];
        Check(fx.AvatarAnchor is {Length:2}&&fx.AvatarAnchor[0]==360&&fx.AvatarAnchor[1]==736);
        return pack;
    }
}
#endif
