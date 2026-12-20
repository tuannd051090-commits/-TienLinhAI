using System.Windows;
using System.IO;
using System.Reflection;
using System.Windows.Media;

using System.Diagnostics;
using TienLinh;

class Driver {
    static readonly string Output=Path.Combine(AppContext.BaseDirectory,"results.txt");
    static void Log(string s)=>File.AppendAllText(Output,s+Environment.NewLine);
    static BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static void Set(Pet pet,string name,object value)=>typeof(Pet).GetField(name,flags)!.SetValue(pet,value);
    [STAThread] static int Main(){
        File.WriteAllText(Output,"");
        try{
            var app=new Application();
            using var store=new Store(":memory:");
            var pet=new Pet(store);
            var actor=(CharacterRenderer)pet.Content;
            Set(pet,"paused",true);
            pet.Loaded+=async (_,_)=>{
                try{
                    Assets.Shared.Start();for(int i=0;i<600&&Assets.Shared.Pack==null;i++)await Task.Delay(100);
                    var pack=Assets.Shared.Pack??throw new Exception(Assets.Shared.Status);
                    Log(Assets.Shared.Root+" "+Assets.Shared.Status+" default="+actor.ActualWidth+"x"+actor.ActualHeight);
                    if(pack.Count!=23)throw new Exception("count");

                    await Task.Delay(5000);
                    using var proc=Process.GetCurrentProcess();
                    foreach(var pose in new[]{Pose.Idle,Pose.Run,Pose.Magic,Pose.Run,Pose.Magic,Pose.Idle}){
                        typeof(Pet).GetMethod("Select",flags)!.Invoke(pet,new object[]{pose,20d});
                        await Task.Delay(600);
                        var clip=Assets.Shared.Pack!.Resolve(pose,0,0);
                        int prev=actor.FrameIndex,miss=0;
                        var times=new List<double>();
                        proc.Refresh();
                        var cpu=proc.TotalProcessorTime;
                        var sw=Stopwatch.StartNew();
                        void Sample(object? s,EventArgs e){
                            int index=actor.FrameIndex;
                            if(prev==index)return;
                            miss+=(index-prev-1+clip.Frames.Length)%clip.Frames.Length;
                            prev=index;times.Add(sw.Elapsed.TotalMilliseconds);
                        }
                        if(pose!=Pose.Idle)CompositionTarget.Rendering+=Sample;
                        await Task.Delay(6000);
                        CompositionTarget.Rendering-=Sample;
                        proc.Refresh();
                        double usage=(proc.TotalProcessorTime-cpu).TotalMilliseconds/sw.Elapsed.TotalMilliseconds*100/Environment.ProcessorCount;
                        var gaps=times.Zip(times.Skip(1),(a,b)=>b-a).Order().ToArray();
                        Log(FormattableString.Invariant($"{pose} CPU={usage:F2}% cores={Environment.ProcessorCount} WS={proc.WorkingSet64/1048576d:F1}MiB private={proc.PrivateMemorySize64/1048576d:F1}MiB changes={times.Count} missed={miss} observed={times.Count/sw.Elapsed.TotalSeconds:F2}fps max={gaps.DefaultIfEmpty().Max():F1}ms"));
                    }
                    pet.Close();
                }catch(Exception e){Log(e.ToString());app.Shutdown(1);}
            };
            return app.Run(pet);
        }catch(Exception ex){Log(ex.ToString());return 1;}
    }
}
