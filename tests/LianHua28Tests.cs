using System.Windows;
using TienLinh;
using Xunit;

public sealed class LianHua28Tests
{
    [Fact]
    public void ApprovedFramesAreAvailableForBothLayers()
    {
        var pack = SpellPack.Load(Assets.Shared.Root);
        var lotus = Assert.IsType<LianHua28Frames>(pack.Lotus28);
        for(int i=0;i<LianHua28Frames.FrameCount;i++){
            Assert.True(lotus.Frame(true,i).IsFrozen);
            Assert.True(lotus.Frame(false,i).IsFrozen);
        }
        Assert.Equal(440,lotus.Frame(true,54).PixelWidth);
        Assert.Equal(396,lotus.Frame(true,54).PixelHeight);
        Assert.Equal(300,lotus.Frame(false,54).PixelHeight);
    }

    [Theory]
    [InlineData(0,0)]
    [InlineData(2249,53)]
    [InlineData(2250,54)]
    [InlineData(5499,131)]
    public void ReviewFramesUseRealCastTime(double ms,int expected)
    {
        Assert.Equal(expected,LianHua28Frames.FrameAt(ms,false));
        Assert.Equal(expected-expected%2,LianHua28Frames.FrameAt(ms,true));
    }

    [Fact]
    public void ApprovedLayersAreMirroredAroundTheLiveFoot()
    {
        var pack = SpellPack.Load(Assets.Shared.Root);
        var engine = new SpellEngine();
        var foot = new Point(500,500);
        Assert.True(engine.Render(pack,SpellId.LianHua,2250,foot,200,1,1,false,false));
        var rightBack = engine.Back.Bounds;
        var rightFront = engine.Front.Bounds;
        Assert.True(engine.Render(pack,SpellId.LianHua,2250,foot,200,-1,1,false,false));
        Assert.Equal(rightBack.Width,engine.Back.Bounds.Width,6);
        Assert.Equal(rightFront.Width,engine.Front.Bounds.Width,6);
        Assert.Equal(2*foot.X-rightBack.Right,engine.Back.Bounds.Left,6);
        Assert.Equal(2*foot.X-rightFront.Right,engine.Front.Bounds.Left,6);
        Assert.False(engine.Render(pack,SpellId.LianHua,5500,foot,200,1,1,false,false));
        Assert.True(engine.Back.Bounds.IsEmpty);
        Assert.True(engine.Front.Bounds.IsEmpty);
    }
}
