using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using Forms=System.Windows.Forms;
using RectI=System.Drawing.Rectangle;

namespace TienLinh;
static class Program
{
    internal static string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TienLinhAI");
    internal static void Log(Exception ex){
        try{File.AppendAllText(Path.Combine(Folder,"events.jsonl"),JsonSerializer.Serialize(new{time=DateTime.UtcNow,error=ex.GetType().Name,ex.StackTrace})+"\n");}catch{}
    }
    [STAThread] static int Main(string[] args)
    {
        bool smoke=args.Contains("--smoke");
        bool previewOnly=args.Contains("--preview");
        if(smoke)Folder=Path.Combine(Path.GetTempPath(),"TienLinh-"+Guid.NewGuid());
        using var mutex=new Mutex(true,smoke||previewOnly?Guid.NewGuid().ToString():@"Local\TienLinhAI.Desktop",out bool first);
        if(!first)return 0;
        try{
            Directory.CreateDirectory(Folder);
            Native.SetProcessDpiAwarenessContext(-4);
            var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
            app.DispatcherUnhandledException+=(_,e)=>{Log(e.Exception);e.Handled=true;app.Shutdown(1);};
#if NET10_0_OR_GREATER
            if(smoke&&previewOnly)Assets.IsolatePreviewTest();
            app.Startup+=(_,_ )=>{if(previewOnly)Assets.Shared.Start();};
            if(previewOnly){
                var preview=new AnimationPreview();
                if(smoke)preview.Loaded+=async (_,_)=>await preview.VerifyAsync();
                return app.Run(preview);
            }
#endif
            using var services=new ServiceCollection().AddSingleton(_=>new Store(Path.Combine(Folder,"pet.db")))
                .AddSingleton<Pet>().BuildServiceProvider();
            var pet=services.GetRequiredService<Pet>();
            if(smoke)pet.Testing=true;
            if(smoke)pet.Loaded+=async (_,_)=>{
                await Task.Delay(1100);
                await pet.Check();
                await Task.Delay(1500);
                pet.Close();
            };
            return app.Run(pet);
        }catch(Exception ex){
            Log(ex);
            if(!smoke)MessageBox.Show("Không mở được Tiên Linh. Xem events.jsonl tại "+Folder);
            return 1;
        }
    }
}
public partial class Pet:Window
{
    internal bool Testing {get;set;}
    readonly Store db;
    readonly Progress p;
    readonly ICharacterRenderer fairy=new CharacterRenderer();
    readonly DispatcherTimer timer=new(DispatcherPriority.Render);
    readonly Forms.NotifyIcon tray=new();
    readonly Random rng=new();
    nint handle,power;
    bool paused,through,drag,hidden,locked,asleep,dark,full,reading;
    string reason="Đang kiểm tra";
    long check,save,scan,next,frame;
    Pose pose=Pose.Idle;
    IconSpot[] icons=[];
    RectI work,active;
    double x,y,tx,ty,originY,startX,elapsed,duration;
    bool flip;
    Pose arrival;
    public Pet(Store storage)
    {
        db=storage;p=db.Load();
        WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
        AllowsTransparency=true;Background=Brushes.Transparent;ShowInTaskbar=false;ShowActivated=false;
        Topmost=p.Top;Opacity=Math.Clamp(p.Alpha,.25,1);
        Content=fairy.View;Height=Math.Clamp(p.Size,120,340);Width=Height*180/210;
        fairy.Equip(p.Dress,p.Sword);
        var area=Forms.Screen.PrimaryScreen!.WorkingArea;
        x=p.X??area.Right-300;y=p.Y??area.Bottom-320;
        Left=x;Top=y;
        SourceInitialized+=(_,_)=>{
            var source=(HwndSource)PresentationSource.FromVisual(this);
            handle=source.Handle;Native.Style(handle,false);
            power=Native.Power(handle);source.AddHook(Message);
            SystemEvents.SessionSwitch+=Session;
            SystemEvents.PowerModeChanged+=Power;
            SetupTray();
        };
        Loaded+=(_,_)=>{
            Place();Select(Pose.Idle,3);
#if NET10_0_OR_GREATER
            Assets.Shared.SetDisplayHeight(H);
            Assets.Shared.Start();
#endif
            timer.Tick+=Tick;timer.Interval=TimeSpan.FromMilliseconds(33);timer.Start();
        };
        fairy.View.MouseLeftButtonDown+=(_,e)=>{
            if(e.ClickCount==2){Profile();return;}
            drag=true;Select(Pose.Dragged,10);
            var a=Forms.Cursor.Position;startX=a.X-x;originY=a.Y-y;
            fairy.View.CaptureMouse();
        };
        fairy.View.MouseMove+=(_,_)=>{
            if(!drag)return;
            var a=Forms.Cursor.Position;x=a.X-startX;y=a.Y-originY;Place();
        };
        fairy.View.MouseLeftButtonUp+=(_,_)=>fairy.View.ReleaseMouseCapture();
        fairy.View.LostMouseCapture+=(_,_)=>{drag=false;Select(Pose.Happy,2);Save();};
        fairy.View.MouseRightButtonUp+=(_,_)=>tray.ContextMenuStrip!.Show(Forms.Cursor.Position);
        Closed+=(_,_)=>{
            timer.Stop();SystemEvents.SessionSwitch-=Session;SystemEvents.PowerModeChanged-=Power;
            if(power!=0)Native.UnregisterPowerSettingNotification(power);
            tray.Visible=false;tray.Dispose();Save();
        };
    }
    void Save(){
        p.X=x;p.Y=y;db.Save(p);save=Environment.TickCount64+30000;
    }
    void ResetClock(){
        p.Tick(Environment.TickCount64,false,DateTime.Now);check=0;Save();
    }
    void Session(object sender,SessionSwitchEventArgs e)=>Dispatcher.InvokeAsync(()=>{
        if(e.Reason is SessionSwitchReason.SessionLock or SessionSwitchReason.RemoteDisconnect or SessionSwitchReason.ConsoleDisconnect)locked=true;
        if(e.Reason is SessionSwitchReason.SessionUnlock or SessionSwitchReason.RemoteConnect or SessionSwitchReason.ConsoleConnect)locked=false;
        ResetClock();
    });
    void Power(object sender,PowerModeChangedEventArgs e)=>Dispatcher.InvokeAsync(()=>{
        if(e.Mode==PowerModes.Suspend)asleep=true;
        if(e.Mode==PowerModes.Resume)asleep=false;
        ResetClock();
    });
    nint Message(nint h,int msg,nint w,nint l,ref bool handled){
        if(msg==0x218&&w==0x8013&&l!=0){dark=Marshal.ReadInt32(l,20)==0;ResetClock();}
        return 0;
    }
    double Scale=>VisualTreeHelper.GetDpi(this).DpiScaleX;
    double W=>Width*Scale;
    double H=>Height*Scale;
    [DllImport("user32")] static extern bool SetWindowPos(nint h,nint after,int x,int y,int cx,int cy,int flags);
    void Place(){
        work=Forms.Screen.FromPoint(new((int)(x+W/2),(int)(y+H/2))).WorkingArea;
        x=Math.Clamp(x,work.Left,Math.Max(work.Left,work.Right-W));
        y=Math.Clamp(y,work.Top,Math.Max(work.Top,work.Bottom-H));
        SetWindowPos(handle,0,(int)x,(int)y,0,0,21);
    }
    void Select(Pose state,double seconds=5){
        if(timer.IsEnabled)timer.Interval=TimeSpan.FromMilliseconds(1);
        Detach();pose=state;next=Environment.TickCount64+(long)(seconds*1000);duration=0;
    }
    void Move(Pose state,double a,double b,Pose end){
        if(timer.IsEnabled)timer.Interval=TimeSpan.FromMilliseconds(1);
        Detach();startX=x;originY=y;tx=a;ty=b;flip=a<x;arrival=end;elapsed=0;
        duration=Math.Clamp(Math.Sqrt(Math.Pow(a-x,2)+Math.Pow(b-y,2))/(state==Pose.Walk?70:230),.5,7);
        pose=state;
    }
    void Choose(){
        if(p.Quiet||Native.Inactive()){Select(p.Quiet?Pose.Meditation:Pose.Sleep,12);return;}
        double a=work.Left+rng.NextDouble()*(work.Width-W),b=work.Bottom-H;
        switch(rng.Next(10)){
            case 0:case 1:Explore();break;
            case 2:Edge();break;
            case 3:Move(Pose.Fly,a,work.Top+rng.NextDouble()*(work.Height-H),Pose.Meditation);break;
            case 4:Select(Pose.Sleep,12);break;
            case 5:Select(Pose.Meditation,12);break;
            case 7:CursorTrip();break;
            case 6:Select(Pose.Magic,3);break;
            default:Move(Math.Abs(y-b)>20?Pose.Fall:rng.Next(2)==0?Pose.Walk:Pose.Run,a,b,Pose.Landing);break;
        }
    }
    async void ReadIcons(){
        reading=true;
        try{icons=await Task.Run(Native.Icons);}finally{reading=false;}
    }
    void Tick(object? sender,EventArgs e){
        long now=Environment.TickCount64;
        if(now>=check){
            check=now+500;
#if NET10_0_OR_GREATER
            Assets.Shared.SetDisplayHeight(H);
#endif
            active=Native.Active(handle);
            if(active.Width>W && active.Height>100)foreground=Native.GetForegroundWindow();
            var screen=Forms.Screen.FromHandle(handle);
            full=active.Contains(screen.Bounds);
            if((hidden||full)==IsVisible){if(IsVisible)Hide();else Show();}
            string old=reason;
            reason=hidden?"Đã ẩn":full?"Toàn màn hình":locked?"Khóa máy":dark?"Tắt màn hình":asleep?"Ngủ":
                !IsVisible||!Native.Bounds(handle).IntersectsWith(screen.Bounds)?"Ngoài màn hình":
                Native.Covered(handle,Native.Bounds(handle))?"Bị che":"Đang tích lũy";
            var before=Stage.At(p.Total);
            bool up=p.Tick(now,reason=="Đang tích lũy",DateTime.Now);
            if(up||before.Level!=Stage.At(p.Total).Level){
                Select(up?Pose.Breakthrough:Pose.Celebration);
                
                if(!p.Quiet&&!Testing)tray.ShowBalloonTip(4000,"Tiểu Thanh Y",Stage.At(p.Total).ToString(),Forms.ToolTipIcon.Info);
                Save();
            }
            if(old!=reason||now>=save)Save();
            if(!drag && work!=screen.WorkingArea)Place();
            if(now>=scan&&!reading&&IsVisible&&!paused&&!p.Quiet){scan=now+(target==null?16000:2000);ReadIcons();}
            RefreshProfile();
        }
        var dt=Math.Clamp((now-frame)/1000d,0,.1);frame=now;
        bool rest=!IsVisible||dark||locked||asleep;
        if(rest){timer.Interval=TimeSpan.FromMilliseconds(500);return;}
        if(!paused&&!drag){
            Follow(now);
            if(duration>0){
                elapsed+=dt;double f=Math.Min(1,elapsed/duration);
                var u=pose is Pose.Fly or Pose.Jump?Route.Ease(f):f;
                x=startX+(tx-startX)*u;
                y=originY+(ty-originY)*(pose==Pose.Fall?f*f:u)-(pose==Pose.Jump?Route.Arc(f,Math.Min(originY,ty)-work.Top):0);
                Place();
                if(f>=1){
                    duration=0;pose=arrival;
                    next=now+(arrival==Pose.Landing?600:5000);
                }
            }else if(now>=next){
                if(perch!=0&&!walkingEdge)Patrol();
                else Choose();
            }
        }
        long renderTime=Environment.TickCount64;
        double delay=fairy.DrawLive(pose,renderTime/1000d,flip,p.Quiet);
        if((duration>0&&!paused)||drag)delay=Math.Min(delay,30);
        if(perch!=0)delay=Math.Min(delay,80);
        if(!paused&&!drag&&duration==0)delay=Math.Min(delay,next-renderTime);
        delay=Math.Min(delay,check-renderTime);
        timer.Interval=TimeSpan.FromMilliseconds(Math.Max(1,delay-(Environment.TickCount64-renderTime)));
    }
    internal async Task Check(){
        foreach(Pose s in Enum.GetValues<Pose>())fairy.Draw(s,1,false,false);
        if(!IsVisible||Native.Bounds(handle).Width<80)throw new InvalidOperationException();
        Profile();
        await Task.Delay(650);
        panel!.Close();
        hidden=true;Hide();ResetClock();
        long initial=p.Total;
        await Task.Delay(1300);
        if(p.Total!=initial)throw new InvalidOperationException("Hidden time counted");
        hidden=false;Show();ResetClock();
        await Task.Delay(1600);
        if(p.Total<=initial)throw new InvalidOperationException("Visible time missing");
        Explore();
        bool found=target!=null;
        if(found){
            duration=.6;
            await Task.Delay(1100);
            if(target==null||pose!=Pose.Sit)throw new InvalidOperationException("Icon");
        }
        await CheckWindow();
        Move(Pose.Fly,x+50,y-60,Pose.Fly);await Task.Delay(900);
        long observed=p.Total;
        await CheckRewards();
        Select(Pose.Sleep);
        Save();
        if(db.Load().Total!=p.Total)throw new InvalidDataException();
        File.WriteAllText(Path.Combine(Program.Folder,"smoke.txt"),$"WPF {Native.Bounds(handle)} | {reason} | {observed}ms | Icons {icons.Length}, landed={found} | window moved, patrolled, closed | synthetic realm, reward, checkpoint OK");
        Save();
    }
}



