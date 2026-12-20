using System.IO;
using TienLinh;
using Xunit;
public class Checks
{
    [Fact] public void Boundaries()
    {
        Assert.Equal(15,Stage.All.Length);
        for(int i=1;i<Stage.All.Length;i++){
            long t=Stage.All[i].Hours*3600000L;
            Assert.Equal(i,Stage.At(t).Index);
            Assert.Equal(10,Stage.At(t-1).Level);
            Assert.Equal(i==14?10:1,Stage.At(t).Level);
        }
        Assert.Equal(2,Stage.At(2880000).Level);
        Assert.Throws<ArgumentOutOfRangeException>(()=>Stage.At(-1));
    }
    [Fact] public void Visibility()
    {
        var p=new Progress();
        foreach(var t in new[]{0,1000,2000,3000,4000,5000,500000})
            p.Tick(t,t!=2000,DateTime.Today.AddDays(t==5000?-1:0));
        Assert.Equal(3000,p.Total);
        Assert.Equal(2,p.Days.Count);
    }
    [Fact] public void Reopen()
    {
        string file=Path.GetTempFileName();
        try{
            var p=new Progress{Total=28799000};
            p.Days["old"]=p.Total;
            p.Tick(0,true,DateTime.Today);
            Assert.True(p.Tick(1000,true,DateTime.Today));
            using(var db=new Store(file)){db.Save(p);db.Save(p);}
            using var again=new Store(file);
            var q=again.Load();
            Assert.Single(q.History);
            Assert.Equal(28800000,q.Total);
            Assert.Equal(0,q.Session);
        }finally{File.Delete(file);}
    }

    [Fact] public void Snapshot()
    {
        var file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".db");
        try{
            using var db=new Store(":memory:");
            var p=new Progress();
            p.Tick(0,true,DateTime.Today);
            p.Tick(1234,true,DateTime.Today);
            db.Save(p);
            db.Backup(file);
            using var snapshot=new Store(file);
            Assert.Equal(1234,snapshot.Load().Total);
            Assert.Throws<IOException>(()=>db.Backup(file));
        }finally{File.Delete(file);}
    }
}

