using TienLinh;
using Xunit;
public class PlaybackTests
{
    [Theory]
    [InlineData(14)]
    [InlineData(10)]
    public void NoSkippingAfterLateTick(int fps){
        var player=new Playback();
        player.Reset(0,fps);
        int previous=0;
        foreach(double tick in new[]{0,.02,.15,.19,.45,.52,5,5.01,5.4,5.6,6.0,6.12}){
            int index=player.Advance(tick,fps,6,true);
            Assert.True(index==previous||index==(previous+1)%6);
            previous=index;
        }
        Assert.NotEqual(0,previous);
    }
    [Fact] public void HoldsAndRestarts(){
        var player=new Playback();
        player.Reset(1,8);
        Assert.Equal(125,player.DelayMs(1,3,false));
        Assert.Equal(1,player.Advance(1.125,8,3,false));
        Assert.Equal(2,player.Advance(1.25,8,3,false));
        Assert.Equal(2,player.Advance(42,8,3,false));
        player.Reset(45,14);
        Assert.Equal(0,player.Index);
    }
}
