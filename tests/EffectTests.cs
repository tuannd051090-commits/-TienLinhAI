using System.Windows;
using System.IO;
using Xunit;
using TienLinh;

public class EffectTests
{
    static VfxPack Pack()=>VfxPack.Load(Assets.Shared.Root);
    [Fact] public void AllPosesBothDirectionsAndNegativeCoordinates(){
        var pack=Pack();
        Assert.Equal(32,pack.Images.Count);
        Assert.Equal(28,pack.Profiles.Count);
        Assert.Equal(28,pack.Profiles.Values.SelectMany(p=>p.Layers).Select(l=>l.Texture).Distinct().Count());
        var fx=new VfxEngine();
        foreach(var pose in Enum.GetValues<Pose>())
        foreach(int d in new[]{-1,1})
        foreach(double dpi in new[]{1,1.25,1.5}){
            fx.Clear();
            var v=new VfxOptions{Quality="high"};
            var area=Rect.Empty;
            double h=200*dpi;
            for(int t=0;t<=pack.Profiles[pose.ToString()].CycleMs;t+=50){
                fx.Update(pack,pose,t,new(new(-700+d*t*.1,320),h,d),v);
                area.Union(fx.Back.Bounds);area.Union(fx.Front.Bounds);
                Assert.InRange(fx.Count,0,15);
                Assert.InRange(fx.Ribbon.Count,0,112);
                if(pose==Pose.Magic&&t==2500)Assert.True(fx.Front.Bounds.Width>2.9*h);
            }
            Assert.False(area.IsEmpty,pose.ToString());
            if(pose==Pose.Breakthrough)Assert.True(fx.Back.Bounds.IsEmpty&&fx.Front.Bounds.IsEmpty);
        }
    }
    [Fact] public void TrailRemainsAtEmissionAndExpires(){
        var fx=new VfxEngine();var pack=Pack();var v=new VfxOptions();
        void At(int ms,int x,int d=1,Pose pose=Pose.Fly)=>fx.Update(pack,pose,ms,new(new(x,200),200,d),v);
        At(0,10);At(100,50);Assert.True(fx.Ribbon.Count>0);
        var first=fx.Ribbon.At(0);
        At(200,20,-1);Assert.Equal(first,fx.Ribbon.At(0));
        At(300,20,-1,Pose.Idle);At(550,20,-1,Pose.Idle);Assert.Equal(0,fx.Ribbon.Count);
        At(700,20);At(800,100);At(1700,100);Assert.True(fx.Back.Bounds.IsEmpty);
        At(1800,120);v.Enabled=false;At(1801,180);Assert.True(fx.Back.Bounds.IsEmpty&&fx.Ribbon.Count==0);
    }
    [Fact] public void InvalidPackFailsBeforeRendering(){
        var dir=Directory.CreateTempSubdirectory();
        try{
            var v=Directory.CreateDirectory(Path.Combine(dir.FullName,"vfx"));
            v.CreateSubdirectory("textures");
            var path=Path.Combine(v.FullName,"effects.json");
            File.WriteAllText(path,"{");
            Assert.ThrowsAny<System.Text.Json.JsonException>(()=>VfxPack.Load(dir.FullName));
            File.WriteAllText(path,File.ReadAllText(Path.Combine(Assets.Shared.Root,"vfx","effects.json")).Replace("textures/","../"));
            Assert.Throws<InvalidDataException>(()=>VfxPack.Load(dir.FullName));
        }finally{dir.Delete(true);}
    }
}
