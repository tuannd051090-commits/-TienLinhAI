#if NET10_0_OR_GREATER
using System.IO;
using System.Text.Json;
using System.Windows.Media.Imaging;

namespace TienLinh;

internal record FxKey(double T,double Scale,double Opacity,double RotateDeg,double[] OffsetH);
internal record FxLayer(string Texture,string Layer,string Mode,double WidthH,double[] OffsetH,double[] Pivot,
    int StartMs,int DurationMs,bool MirrorWithFacing,FxKey[] Keyframes,int EmitIntervalMs,int LifetimeMs,
    int MaxInstances,double MinSpeedHPerSecond)
{
    public bool Particle=>Texture is "ice-stars" or "gold-glint" or "celebration-stars";
    public int Priority=>Texture switch {
        "heaven-lightning" or "gold-pillar" or "gold-shockwave" or "divine-lotus" or "magic-shockwave"=>0,
        "magic-seal" or "ice-lotus" or "gold-formation" or "lotus-halo" or "lotus-ground-ring"=>1,
        _=>Particle?4:Texture=="magic-ribbon"?3:2
    };
}
internal record FlightConfig(string Renderer,double[] SwordTailOffsetH,double VelocityFilterMs,double BoostStartHps,double BoostFullHps,double BoostMinAccelerationHps2,double BoostCooldownMs);
internal record FxProfile(int CycleMs,bool Loop,FxLayer[] Layers,string? Renderer=null);
internal record FxQuality(double AlphaMultiplier,int MaxTrailInstances,int MaxAttachedLayers,int MaxFPS);
internal record FxFile(string File,int Width,int Height);
internal record VfxPack(int SchemaVersion,Dictionary<string,FxFile> Textures,Dictionary<string,FxProfile> Profiles,
    Dictionary<string,FxQuality> Quality)
{
    internal FlightConfig Flight=null!;
    internal readonly Dictionary<string,BitmapSource> Images=new();
    internal readonly Dictionary<string,BitmapSource> MagicImages=new();
    internal static VfxPack? Shared {get;private set;}
    static int generation;
    internal static async Task Reload(){
        int request=++generation;
        try{
            var pack=await Task.Run(()=>Load(Assets.Shared.Root));
            if(request==generation)Shared=pack;
        }catch(Exception e){Program.Log(e);}
    }
    internal static VfxPack Load(string root){
        var dir=Path.Combine(root,"vfx");
        static void Check(bool valid){if(!valid)throw new InvalidDataException("VFX V1");}
        static bool Pair(double[] v)=>v.Length==2&&v.All(x=>Math.Abs(x)<=4);
        static void Local(string path)=>Check(!File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint));
        Local(dir);Local(Path.Combine(dir,"textures"));
        var json=Path.Combine(dir,"effects.json");
        Local(json);Check(new FileInfo(json).Length<1024*1024);
        var pack=JsonSerializer.Deserialize<VfxPack>(File.ReadAllBytes(json),JsonSerializerOptions.Web)!;
        Check(pack.SchemaVersion==1&&pack.Textures.Count is >0 and <=64);
        foreach(var name in new[]{"low","balanced","high"}){
            var q=pack.Quality[name];
            Check(q.MaxFPS is >=1 and <=60&&q.MaxAttachedLayers is >0 and <=32&&
                  q.MaxTrailInstances is >0 and <=32&&q.AlphaMultiplier is >=0 and <=1);
        }
        var magicTextures=pack.Profiles
            .Where(pair=>Enum.TryParse<Pose>(pair.Key,out var pose)&&SpellClarity.IsMagicPose(pose))
            .SelectMany(pair=>pair.Value.Layers.Select(layer=>layer.Texture)).ToHashSet();
        long pixels=0;
        foreach(var (id,f) in pack.Textures){
            Check(id.Length>0&&id.All(c=>char.IsAsciiLetterOrDigit(c)||c=='-')&&f.File==$"textures/{id}.png");
            var path=Path.Combine(dir,f.File);
            Local(path);
            Check(f.Width is >0 and <=2048&&f.Height is >0 and <=2048&&(pixels+=f.Width*f.Height)<=16000000);
            using var stream=File.OpenRead(path);
            Check(stream.Length<=16000000);
            var png=new PngBitmapDecoder(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.None);
            var frame=png.Frames[0];
            Check(png.Frames.Count==1&&frame.PixelWidth==f.Width&&frame.PixelHeight==f.Height);
            var image=new CachedBitmap(frame,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
            image.Freeze();pack.Images.Add(id,image);
            if(magicTextures.Contains(id))pack.MagicImages.Add(id,SpellClarity.Grade(image));
        }
        foreach(var name in Enum.GetNames<Pose>()){
            var profile=pack.Profiles[name];
            Check(profile.CycleMs is >0 and <=60000&&(name=="Fly"?profile.Renderer=="flightRibbonV2"&&profile.Layers.Length==0:profile.Layers.Length is >0 and <=32));
            foreach(var l in profile.Layers){
                Check(pack.Images.ContainsKey(l.Texture)&&l.Layer is "back" or "front"&&l.Mode is "worldTrail" or "attached"
                    &&l.WidthH is >0 and <=4&&Pair(l.OffsetH)&&Pair(l.Pivot)&&l.Pivot.All(v=>v>=0&&v<=1)
                    &&l.StartMs>=0&&l.DurationMs>0&&l.StartMs+(long)l.DurationMs<=profile.CycleMs);
                if(l.Mode=="worldTrail")Check(l.LifetimeMs is >0 and <=5000&&l.MaxInstances is >0 and <=32&&l.EmitIntervalMs>0);
                var keys=l.Keyframes;
                Check(keys.Length>=2&&keys[0].T==0&&keys[^1].T==1);
                double last=-1;
                foreach(var k in keys){
                    Check(k.T>last&&Pair(k.OffsetH)&&k.Scale is >0 and <=4&&k.Opacity is >=0 and <=1&&Math.Abs(k.RotateDeg)<=3600);
                    last=k.T;
                }
            }
            // Stable priority order keeps the original painter order within each group.
            pack.Profiles[name]=profile with {Layers=profile.Layers.OrderBy(l=>l.Priority).ToArray()};
        }
        var file=Path.Combine(dir,"flight-vfx.json");
        Check(File.Exists(file));Local(file);Check(new FileInfo(file).Length<65536);
        var flight=JsonSerializer.Deserialize<FlightConfig>(File.ReadAllBytes(file),JsonSerializerOptions.Web)!;
        Check(flight.Renderer=="flightRibbonV2"&&Pair(flight.SwordTailOffsetH)&&flight.VelocityFilterMs is >0 and <=1000&&
              flight.BoostStartHps>0&&flight.BoostFullHps>flight.BoostStartHps&&flight.BoostCooldownMs>=0&&flight.BoostMinAccelerationHps2>=0);
        pack.Flight=flight;
        return pack;
    }
}
#endif
