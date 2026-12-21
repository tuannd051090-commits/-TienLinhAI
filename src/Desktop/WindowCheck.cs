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
        if(foundationEffect.Available)throw new InvalidOperationException("Early unlock");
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
        await Task.Delay(4650);
        if(pose!=Pose.Happy||db.Load().History.Count!=1)throw new InvalidOperationException("After breakthrough");
        UpdateFoundationMenu();
        if(!foundationEffect.Available||!foundationEffect.Enabled)throw new InvalidOperationException("Missing replay");
        long beforeReplay=p.Total;
        foundationEffect.PerformClick();
        if(!replayingFoundation||pose!=Pose.Breakthrough)throw new InvalidOperationException("Replay start");
        await Task.Delay(4800);
        if(p.Total!=beforeReplay||p.History.Count!=1)throw new InvalidOperationException("Replay credit");
        await Task.Delay(650);
        if(replayingFoundation||pose!=Pose.Happy||reward!=null||db.Load().History.Count!=1)
            throw new InvalidOperationException("Replay end");
    }
}
