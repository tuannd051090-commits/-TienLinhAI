using System.IO;
using System.Security.Cryptography;
using System.Windows;
using TienLinh;
using Xunit;

public class SpellTests
{
    [Fact]
    public void SpellPackLoadsAndAvatarMatchesMeditationCast(){
        var pack=SpellPack.Load(Assets.Shared.Root);
        Assert.Equal(8,pack.Spells.Count);
        Assert.True(pack.PoseImages.ContainsKey("meditation-cast"));
        Assert.True(pack.PoseImages.ContainsKey("standing-cast"));
        Assert.True(pack.Images.ContainsKey("divine-avatar"));

        var spellsDir=Path.Combine(Assets.Shared.Root,"spells");
        byte[] castHash=SHA256.HashData(File.ReadAllBytes(Path.Combine(spellsDir,"poses","meditation-cast.png")));
        byte[] avatarHash=SHA256.HashData(File.ReadAllBytes(Path.Combine(spellsDir,"textures","divine-avatar.png")));
        Assert.Equal(castHash,avatarHash);

        var fx=pack.Spells["FaXiang"];
        Assert.Equal(7400,fx.DurationMs);
        Assert.Equal("meditation-cast",fx.Pose);
        Assert.Equal(3.2,fx.AvatarHeightH);
        Assert.Equal(2.3,fx.ReducedAvatarHeightH);
        Assert.Equal(0.65,fx.AvatarMaxOpacity);
        Assert.Equal(64,fx.DissolveParticles);
        Assert.Equal(new[]{360,736},fx.AvatarAnchor);
    }

    [Theory]
    [InlineData(SpellId.BingJing,2300,true)]
    [InlineData(SpellId.BingJing,2300,false)]
    [InlineData(SpellId.LiuHuo,2400,true)]
    [InlineData(SpellId.LiuHuo,2400,false)]
    [InlineData(SpellId.JinZhong,2600,true)]
    [InlineData(SpellId.JinZhong,2600,false)]
    [InlineData(SpellId.BeiDou,2450,true)]
    [InlineData(SpellId.BeiDou,2450,false)]
    [InlineData(SpellId.LianHua,2750,true)]
    [InlineData(SpellId.LianHua,2750,false)]
    [InlineData(SpellId.WanJian,2900,false)]
    [InlineData(SpellId.WanJian,2900,true)]
    [InlineData(SpellId.ZiXiao,2100,false)]
    [InlineData(SpellId.ZiXiao,2100,true)]
    [InlineData(SpellId.FaXiang,3000,false)]
    [InlineData(SpellId.FaXiang,6000,false)]
    [InlineData(SpellId.FaXiang,3000,true)]
    public void SpellEngineRendersAndClearsAtEnd(SpellId id,double ms,bool reduced){
        var pack=SpellPack.Load(Assets.Shared.Root);
        var engine=new SpellEngine();
        Assert.True(engine.Render(pack,id,ms,new Point(500,500),200,1,1,reduced,false));
        Assert.False(engine.Back.Bounds.IsEmpty);
        Assert.False(engine.Front.Bounds.IsEmpty);

        Assert.False(engine.Render(pack,id,ms,new Point(500,500),200,1,1,reduced,true));
        Assert.True(engine.Back.Bounds.IsEmpty);

        int dur=pack.Spells[id.ToString()].DurationMs;
        Assert.False(engine.Render(pack,id,dur,new Point(500,500),200,1,1,reduced,false));
        Assert.True(engine.Back.Bounds.IsEmpty);
    }

    [Fact]
    public void SpellRealmMappingMatchesConfig(){
        var pack=SpellPack.Load(Assets.Shared.Root);
        Assert.True(pack.Defaults.AllowAutoCast);
        Assert.Equal("Luyện Khí",Stage.All[Pet.SpellRealm(SpellId.WanJian)].Name);
        Assert.Equal("Trúc Cơ",Stage.All[Pet.SpellRealm(SpellId.ZiXiao)].Name);
        Assert.Equal("Nguyên Anh",Stage.All[Pet.SpellRealm(SpellId.FaXiang)].Name);
    }
}
