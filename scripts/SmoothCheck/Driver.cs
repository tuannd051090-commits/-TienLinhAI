using System.IO;
using System.Reflection;
using System.Windows;
using System.Diagnostics;
using TienLinh;
class SmoothCheck {
    const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
    [STAThread] static int Main(){
        var folder=Directory.CreateTempSubdirectory("TienLinhSmooth-").FullName;
        var output=Path.Combine(AppContext.BaseDirectory,"smooth-results.txt");
        typeof(Pet).Assembly.GetType("TienLinh.Program")!.GetField("Folder",BindingFlags.NonPublic|BindingFlags.Static)!.SetValue(null,folder);
        var app=new Application();
        using var store=new Store(":memory:");
        var pet=new Pet(store);
        SetTesting();
        void SetTesting()=>typeof(Pet).GetProperty("Testing",flags)!.SetValue(pet,true);
        void Log(string s)=>File.AppendAllText(output,s+Environment.NewLine);
        object Get(object o,string n)=>o.GetType().GetField(n,flags)!.GetValue(o)!;
        void Set(string n,object v)=>typeof(Pet).GetField(n,flags)!.SetValue(pet,v);
        void Select(Pose pose)=>typeof(Pet).GetMethod("Select",flags)!.Invoke(pet,[pose,60d]);
        File.WriteAllText(output,"");
        pet.Loaded+=async (_,_)=>{
            try{
                for(int i=0;i<200&&Assets.Shared.Pack==null;i++)await Task.Delay(100);
                var pack=Assets.Shared.Pack??throw new InvalidOperationException("Missing pack");
                var fx=Get(pet,"fx");

                await Task.Delay(900);
                foreach(var pose in new[]{Pose.Fly,Pose.Magic,Pose.Fly,Pose.Magic}){
                    if(pose==Pose.Fly){
                        Set("paused",false);
                        var target=(double)Get(pet,"x")>500?35d:920d;
                        typeof(Pet).GetMethod("Move",flags)!.Invoke(pet,[pose,target,280d,Pose.Idle]);
                        long timeout=Environment.TickCount64+2500;
                        while((Pose)Get(pet,"pose")==Pose.Jump&&Environment.TickCount64<timeout)await Task.Delay(10);
                        if((Pose)Get(pet,"pose")!=Pose.Fly)throw new InvalidOperationException("Sword launch");
                    }else{Set("paused",true);Select(pose);}
                    var watch=Stopwatch.StartNew();
                    int changes=0,lastFrame=-1;double last=-1;int moves=0;double oldX=-1;
                    var gaps=new List<double>();
                    while(watch.ElapsedMilliseconds<(pose==Pose.Magic?6000:2800)&&(Pose)Get(pet,"pose")==pose){
                        await Task.Delay(8);
                        int index=((CharacterRenderer)pet.Content).FrameIndex;
                        if(index!=lastFrame){lastFrame=index;changes++;}
                        double t=(double)Get(fx,"lastTime");
                        if(t!=last){if(last>=0)gaps.Add(t-last);last=t;}
                        var x=Math.Round((double)Get(pet,"x"));
                        if(x!=oldX){moves++;oldX=x;}
                    }
                    gaps.Sort();
                    Log($"{pose} VFX={gaps.Count*1000/gaps.Sum():F2}/s p95={gaps[(int)(gaps.Count*.95)]}ms positionChanges={moves} frames={changes}");
                }
                // Simulate an asset load which completes after the old 1600ms assertion.
                Select(Pose.Idle);await Task.Delay(200);
                var prop=typeof(Assets).GetProperty("Pack")!;
                prop.SetValue(Assets.Shared,null);
                async Task Restore(){await Task.Delay(2050);prop.SetValue(Assets.Shared,pack);}
                var restore=Restore();
                try{
                    await (Task)typeof(Pet).GetMethod("CheckEffects",flags)!.Invoke(pet,null)!;
                    Log("Delayed pack PASS");
                }catch(Exception ex){Log("Delayed pack FAIL "+ex.Message);throw;}
                await restore;
                pet.Close();
            }catch(Exception e){Log(e.ToString());app.Shutdown(1);}
        };
        return app.Run(pet);
    }
}
