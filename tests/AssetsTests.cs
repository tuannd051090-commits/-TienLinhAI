using System.IO;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using TienLinh;
using Xunit;

public sealed class AssetsTests:IDisposable
{
    readonly string root=Directory.CreateTempSubdirectory("ThanhY-test-").FullName;
    string Manifest=>Path.Combine(root,"animations.json");
    public AssetsTests(){
        foreach(var dir in new[]{"sprites","sheets","atlases"}){
            var path=Directory.CreateDirectory(Path.Combine(root,dir)).FullName;
            var bytes=new byte[8*4*4];bytes[3]=255;bytes[2]=255;bytes[4*4+3]=128;
            var bitmap=BitmapSource.Create(8,4,96,96,PixelFormats.Bgra32,null,bytes,32);
            var encoder=new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var output=File.Create(Path.Combine(path,"test.png"));encoder.Save(output);
        }
        Write(4);
    }
    void Write(double fps){
        var grid=new{file="sheets/test.png",width=4,height=4,anchor=new[]{2,3},columns=2};
        var sheet=new{fps,loop=true,facing="left",frameCount=2,sheet=grid};
        var png=new{file="sprites/test.png",x=0,y=0,width=8,height=4,anchor=new[]{4,4}};
        var atlas=new{file="atlases/test.png",x=4,y=0,width=4,height=4,anchor=new[]{1,3}};
        var animations=new Dictionary<string,object>{
            ["Idle"]=new{fps,loop=false,facing="right",frameCount=1,frames=new[]{png}},
            ["Walk"]=sheet,
            ["Fly@1-2"]=new{fps,loop=false,facing="right",frameCount=2,frames=new[]{atlas,png}}
        };
        File.WriteAllText(Manifest,JsonSerializer.Serialize(new{version=1,animations}));
    }
    [Fact] public void GridAlphaAndTiming(){
        var pack=SpritePack.Load(root);
        var walk=pack.Resolve(Pose.Walk,0,0);
        Assert.Equal(1,walk.Index(.25));Assert.Equal(0,walk.Index(.5));
        Assert.True(walk.Mirror(false));Assert.False(walk.Mirror(true));
        byte[] data=new byte[64];walk.Frames[1].Image.CopyPixels(data,16,0);
        Assert.Equal(128,data[3]);Assert.Equal(0,data[7]);
        Assert.Equal(2,walk.Frames[1].AnchorX);
    }
    [Fact] public void AtlasAndVariant(){
        var pack=SpritePack.Load(root);
        var fly=pack.Resolve(Pose.Fly,1,2);
        Assert.Equal(1,fly.Index(8));Assert.Equal(1,fly.Frames[0].AnchorX);
        Assert.Equal(4,fly.Frames[0].Image.PixelWidth);
        Assert.Equal(8,fly.Frames[1].Image.PixelWidth);
        Assert.Same(pack.Resolve(Pose.Idle,0,0),pack.Resolve(Pose.Fly,0,0));
    }
    [Fact] public async Task Replacement(){
        var assets=new Assets(root);
        await assets.Reload();
        var first=Assert.IsType<SpritePack>(assets.Pack);
        File.WriteAllText(Manifest,"{");
        await assets.Reload(false);Assert.Same(first,assets.Pack);
        Write(16);await assets.Reload(false);
        Assert.Equal(16,assets.Pack!.Resolve(Pose.Walk,0,0).Fps);
        File.Delete(Manifest);await assets.Reload(false);Assert.Null(assets.Pack);
    }
    [Theory]
    [InlineData("sprites/test.png","../test.png")]
    [InlineData("sprites/test.png","sprites/lost.png")]
    [InlineData("\"x\":4","\"x\":6")]
    [InlineData("[2,3]","[5,3]")]
    [InlineData("\"frameCount\":2","\"frameCount\":7")]
    [InlineData("\"fps\":4","\"fps\":0")]
    [InlineData("\"Idle\"","\"Idel\"")]
    public void InvalidPack(string from,string to){
        var json=File.ReadAllText(Manifest);
        Assert.Contains(from,json);File.WriteAllText(Manifest,json.Replace(from,to));
        Assert.Throws<InvalidDataException>(()=>SpritePack.Load(root));
    }
    public void Dispose()=>Directory.Delete(root,true);
}
