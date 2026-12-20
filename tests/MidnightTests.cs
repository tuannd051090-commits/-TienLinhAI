using TienLinh;
using Xunit;
public sealed class MidnightTests
{
    [Fact] public void SplitOnlyVisibleTime(){
        var p=new Progress();
        var midnight=new DateTime(2026,12,21);
        p.Tick(100,true,midnight.AddMilliseconds(-375));
        p.Tick(600,true,midnight.AddMilliseconds(125));
        Assert.Equal(375,p.Days["2026-12-20"]);
        Assert.Equal(125,p.Days["2026-12-21"]);
        Assert.Equal(500,p.Total);
        p.Tick(700,false,midnight.AddMilliseconds(225));
        p.Tick(850,true,midnight.AddMilliseconds(375));
        Assert.Equal(500,p.Session);
    }
    [Fact] public void ClockJumpDoesNotAddOfflineTime(){
        var p=new Progress();
        p.Tick(500,true,new DateTime(2026,12,12));
        p.Tick(1000,true,new DateTime(2027,12,12));
        Assert.Equal(500,p.Days.Values.Sum());
        Assert.Single(p.Days);
    }
}
