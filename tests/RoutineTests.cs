using TienLinh;
using Xunit;
public class RoutineTests
{
    [Fact] public void QuietAndSleepHavePriority(){
        var r=new Routine();
        Assert.Equal(Intent.Meditate,r.Decide(100,true,true,true,true,6));
        Assert.Equal(Intent.Sleep,r.Decide(200,false,true,true,true,6));
        Assert.Equal(Intent.Greet,r.Decide(300,false,false,false,false,6));
        Assert.Equal(Intent.Cast,r.Decide(400,false,false,false,false,6));
        Assert.Equal(Intent.Roam,r.Decide(500,false,false,false,false,6));
    }
    [Fact] public void RestBetweenReactions(){
        var r=new Routine();
        Assert.Equal(Intent.Greet,r.Decide(0,false,false,true,true,0));
        Assert.Equal(Intent.Assist,r.Decide(2000,false,false,true,true,0));
        Assert.Equal(Intent.Study,r.Decide(3000,false,false,true,true,0));
        Assert.Equal(Intent.Assist,r.Decide(93000,false,false,true,false,0));
        Assert.True(r.Blink(0));Assert.False(r.Blink(2000));Assert.True(r.Blink(4500));
    }
    [Fact] public void RapidInteractions(){
        var r=new Routine();
        Assert.False(r.Impatient(0));Assert.False(r.Impatient(4000));
        Assert.False(r.Impatient(5000));Assert.True(r.Impatient(6200));Assert.False(r.Impatient(6900));
    }
}
