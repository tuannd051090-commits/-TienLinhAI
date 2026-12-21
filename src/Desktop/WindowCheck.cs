using System.Windows;
using System.Windows.Interop;

namespace TienLinh;
public partial class Pet
{
    async Task CheckWindow(){
        var sample=new Window{
            Title="Tiên Linh • Kiểm tra bám mép",ShowActivated=false,ShowInTaskbar=false,
            Width=400,Height=150,WindowStartupLocation=WindowStartupLocation.CenterScreen
        };
        sample.Show();
        try{
            var test=new WindowInteropHelper(sample).Handle;
            int left=work.Left+65, top=work.Top+(int)H+40;
            SetWindowPos(test,0,left,top,(int)W+150,140,20);
            await Task.Delay(300);
            if(!Attach(test))throw new InvalidOperationException("Attach");
            long deadline=Environment.TickCount64+8000;
            while(perch!=0&&pose!=Pose.Sit&&Environment.TickCount64<deadline)await Task.Delay(30);
            if(perch!=test||pose!=Pose.Sit)throw new InvalidOperationException("Land");
            double previousX=x,previousY=y;
            SetWindowPos(test,0,left+64,top+38,0,0,21);
            await Task.Delay(500);
            if(Math.Abs(x-previousX-64)>2||Math.Abs(y-previousY-38)>2)
                throw new InvalidOperationException("Follow");
            Patrol();
            await Task.Delay(450);
            if(pose!=Pose.Walk||Math.Abs(x-previousX-64)<5)throw new InvalidOperationException("Patrol");
        }finally{sample.Close();}
        await Task.Delay(450);
        if(perch!=0)throw new InvalidOperationException("Detach");
    }
    async Task CheckRewards(){
        if(realmItems[0].Available)throw new InvalidOperationException("Early unlock");
        Select(Pose.Meditation,9);
        long extra=Stage.All[1].Hours*3600000L-450-p.Total;
        p.Total+=extra;
        p.Days["test"]=extra;
        Profile();
        drag=true;
        await Task.Delay(1700);
        if(reward!=Pose.Breakthrough||db.Load().History.Count!=1)throw new InvalidOperationException("Deferred reward");
        drag=false;
        await Task.Delay(900);
        if(p.History.Count!=1||pose!=Pose.Breakthrough||db.Load().History.Count!=1)
            throw new InvalidOperationException("Reward");
        panel!.Close();
        p.Dress=p.Sword=1;
        fairy.Equip(p.Dress,p.Sword);
        Save();
        if(db.Load().Dress!=1)throw new InvalidOperationException("Wardrobe");
        await Task.Delay((int)(BreakthroughSeconds*1000)-350);
        if(pose!=Pose.Happy||db.Load().History.Count!=1)throw new InvalidOperationException("After breakthrough");
        UpdateRealmMenu();
        if(!realmItems[0].Available||!realmItems[0].Enabled)throw new InvalidOperationException("Missing replay");
        if(realmItems.Skip(1).Any(i=>i.Available))throw new InvalidOperationException("Early higher realm");
        long beforeReplay=p.Total;
        realmItems[0].PerformClick();
        if(!replayingRealm||pose!=Pose.Breakthrough)throw new InvalidOperationException("Replay start");
        await Task.Delay((int)(BreakthroughSeconds*1000)-200);
        if(p.Total!=beforeReplay||p.History.Count!=1)throw new InvalidOperationException("Replay credit");
        await Task.Delay(650);
        if(replayingRealm||pose!=Pose.Happy||reward!=null||db.Load().History.Count!=1)
            throw new InvalidOperationException("Replay end");
        // --smoke only. Test all menu thresholds and callbacks with the temporary checkpoint.
        for(int index=2;index<Stage.All.Length;index++){
            long total=Stage.All[index].Hours*3600000L;
            p.Days["test"]+=total-p.Total;
            p.Total=total;
            Save();
            UpdateRealmMenu();
            if(realmItems.Count(item=>item.Available)!=index||Stage.At(db.Load().Total).Index!=index)
                throw new InvalidOperationException("Realm unlock "+index);
            realmItems[index-1].PerformClick();
            if(replayRealm!=index||pose!=Pose.Breakthrough)throw new InvalidOperationException("Realm replay "+index);
            Select(Pose.Idle,5);
        }
        UpdateRealmMenu();
        realmItems[0].PerformClick();
        if(replayRealm!=1||p.History.Count!=1)throw new InvalidOperationException("Old replay");
        Select(Pose.Idle,5);
    }
}
