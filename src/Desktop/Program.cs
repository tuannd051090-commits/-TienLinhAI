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
    internal const string PreviewSignal=@"Local\TienLinhAI.Preview";
    internal static string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TienLinhAI");
    internal static void Log(Exception ex){
        try{File.AppendAllText(Path.Combine(Folder,"events.jsonl"),JsonSerializer.Serialize(new{time=DateTime.UtcNow,error=ex.GetType().Name,detail=ex is InvalidOperationException&&ex.StackTrace?.Contains("CheckEffects")==true?ex.Message:null,ex.StackTrace})+"\n");}catch{}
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
            if(previewOnly)app.Startup+=(_,_)=>{Assets.Shared.SetDisplayHeight(840);Assets.Shared.Start();};
            if(previewOnly){
                using var signal=smoke?null:new EventWaitHandle(true,EventResetMode.ManualReset,PreviewSignal);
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
    bool flip,immersive,previewing;
    string SignalName=>Testing?Program.PreviewSignal+"."+Environment.ProcessId:Program.PreviewSignal;
    bool PreviewActive(){
        if(previewing)return true;
        if(!EventWaitHandle.TryOpenExisting(SignalName,out var signal))return false;
        signal.Dispose();return true;
    }
    Pose arrival;
    bool swordTrip,settling;
    double flightHeight;
    SpellId? activeSpell;
    long spellStart,spellCooldownUntil;
    Pose spellReturnPose=Pose.Idle;
    bool spellTestUnlock;
    const double CastSeconds=6, BreakthroughSeconds=8;
    public Pet(Store storage)
    {
        db=storage;p=db.Load();
#if NET10_0_OR_GREATER
        p.Effects??=new();
        IsVisibleChanged+=(_,_)=>{if(!IsVisible)StopEffects();};
        Closed+=(_,_)=>{below?.Close();above?.Close();};
        _=VfxPack.Reload();
        _=SpellPack.Reload();
#endif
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
            Assets.Shared.Changed+=OnAssetsChanged;
            Assets.Shared.Start();
#endif
            timer.Tick+=Tick;timer.Interval=TimeSpan.FromMilliseconds(33);timer.Start();
        };
        fairy.View.MouseLeftButtonDown+=(_,e)=>{
            if(e.ClickCount==2){Profile();return;}
            if(pose==Pose.Breakthrough)return;
            if(pose==Pose.Celebration)reward=pose;
            drag=true;Select(Pose.Dragged,10);
            var a=Forms.Cursor.Position;startX=a.X-x;originY=a.Y-y;
            fairy.View.CaptureMouse();
        };
        fairy.View.MouseMove+=(_,_)=>{
            if(!drag)return;
            var a=Forms.Cursor.Position;x=a.X-startX;y=a.Y-originY;Place();
        };
        fairy.View.MouseLeftButtonUp+=(_,_)=>fairy.View.ReleaseMouseCapture();
        fairy.View.LostMouseCapture+=(_,_)=>{drag=false;
            bool impatient=!p.Quiet&&routine.Impatient(Environment.TickCount64);
            Select(impatient?Pose.Angry:Pose.Happy,2);Save();};
        fairy.View.MouseRightButtonUp+=(_,_)=>tray.ContextMenuStrip!.Show(Forms.Cursor.Position);
        Closed+=(_,_)=>{
            #if NET10_0_OR_GREATER
            Assets.Shared.Changed-=OnAssetsChanged;
#endif
            timer.Stop();SystemEvents.SessionSwitch-=Session;SystemEvents.PowerModeChanged-=Power;
            if(power!=0)Native.UnregisterPowerSettingNotification(power);
            tray.Visible=false;tray.Dispose();Save();
        };
    }
    #if NET10_0_OR_GREATER
    void OnAssetsChanged()=>notifyError=Assets.Shared.LoadFailed;
#endif
    void Save(){
        p.X=x;p.Y=y;db.Save(p);save=Environment.TickCount64+30000;
    }
    void ResetClock(){
#if NET10_0_OR_GREATER
        if(dark||locked||asleep||hidden){CancelSpell(false);StopEffects();}
#endif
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
    [DllImport("user32")] internal static extern bool SetWindowPos(nint h,nint after,int x,int y,int cx,int cy,int flags);
    void Place(){
        work=Forms.Screen.FromPoint(new((int)(x+W/2),(int)(y+H/2))).WorkingArea;
        x=Math.Clamp(x,work.Left,Math.Max(work.Left,work.Right-W));
        y=Math.Clamp(y,work.Top,Math.Max(work.Top,work.Bottom-H));
        SetWindowPos(handle,0,(int)x,(int)y,0,0,21);
    }
    void Select(Pose state,double seconds=5){
        CancelSpell(false);
        replayRealm=0;
        if(timer.IsEnabled)timer.Interval=TimeSpan.FromMilliseconds(1);
#if NET10_0_OR_GREATER
        if(pose==state&&state==Pose.Magic)StopEffects();
        fxDue=0;
#endif
        swordTrip=settling=false;
        Detach();pose=state;next=Environment.TickCount64+(long)(seconds*1000);duration=0;
    }
    void Move(Pose state,double a,double b,Pose end){
        CancelSpell(false);
        replayRealm=0;
        if(timer.IsEnabled)timer.Interval=TimeSpan.FromMilliseconds(1);
        double distance=Math.Sqrt(Math.Pow(a-x,2)+Math.Pow(b-y,2));
        settling=false;
        swordTrip=state==Pose.Fly||((state is Pose.Jump or Pose.Run)&&Route.NeedsSword(distance,H));
        flightHeight=H;
        if(swordTrip)state=Pose.Jump;
        if(state is Pose.Fly or Pose.Jump or Pose.Walk or Pose.Run){
            frame=Environment.TickCount64;
#if NET10_0_OR_GREATER
            fxDue=0;
#endif
        }
        Detach();startX=x;originY=y;tx=a;ty=b;flip=a<x;arrival=end;elapsed=0;
        duration=swordTrip?SwordPath.Duration(distance,H):state==Pose.Jump
            ?Math.Clamp(distance/H*.55,.45,.68)
            :state is Pose.Walk or Pose.Run
                ?Math.Clamp(distance/(H*(state==Pose.Walk?.42:1.2)),.38,7)
                :Math.Clamp(distance/230,.5,7);
        pose=state;
    }
    internal static int SpellRealm(SpellId id)=>id switch{
        SpellId.WanJian=>4, // Hóa Thần
        SpellId.ZiXiao=>6,  // Hợp Thể
        SpellId.FaXiang=>7, // Đại Thừa
        _=>0
    };
    internal bool CastSpell(SpellId id,bool bypassRealm=false){
        long now=Environment.TickCount64;
        if(SpellPack.Shared is not SpellPack sp||!sp.Spells.TryGetValue(id.ToString(),out var def))return false;
        if(!p.Effects.Enabled||hidden||full||drag||locked||asleep||dark)return false;
        if(activeSpell!=null)return false;
        if(!bypassRealm&&!Testing&&!spellTestUnlock){
            if(Stage.At(p.Total).Index<SpellRealm(id))return false;
            if(now<spellCooldownUntil)return false;
        }
        if(id is SpellId.WanJian or SpellId.ZiXiao){
            double need=id==SpellId.WanJian?2.6*H:1.8*H;
            double leftSpace=x+W/2-work.Left,rightSpace=work.Right-(x+W/2);
            double curSpace=flip?leftSpace:rightSpace,altSpace=flip?rightSpace:leftSpace;
            if(curSpace<need&&altSpace>curSpace)flip=!flip;
        }
        spellReturnPose=pose is Pose.Meditation or Pose.Sit or Pose.Idle?pose:Pose.Idle;
        Detach();swordTrip=settling=false;duration=0;replayRealm=0;
        activeSpell=id;spellStart=now;
        spellCooldownUntil=now+sp.Defaults.GlobalCooldownMs;
        pose=id==SpellId.FaXiang?Pose.Meditation:Pose.Magic;
        next=now+def.DurationMs;
        (fairy as CharacterRenderer)?.SetSpellPose(sp.PoseImages[def.Pose]);
        fxDue=0;
        if(timer.IsEnabled)timer.Interval=TimeSpan.FromMilliseconds(1);
        return true;
    }
    internal void CancelSpell(bool restorePose=true){
        if(activeSpell==null)return;
        activeSpell=null;
        (fairy as CharacterRenderer)?.SetSpellPose(null);
        StopEffects();
        if(restorePose&&pose is not (Pose.Breakthrough or Pose.Celebration or Pose.Dragged)){
            pose=spellReturnPose;
            next=Environment.TickCount64+3000;
        }
    }
    readonly Routine routine=new();
    int replayRealm;
    bool replayingRealm=>replayRealm>0;
    Pose? reward;
    long activeSince;
    bool notifyError;
    void Choose(){
        long now=Environment.TickCount64;
        var mouse=Forms.Cursor.Position;
        bool near=Math.Abs(mouse.X-x-W/2)<W && Math.Abs(mouse.Y-y-H/2)<H*.7;
        var intent=routine.Decide(now,p.Quiet,Native.Inactive(),activeSince>0&&now-activeSince>=20000,near,rng.Next(12));
        double a=work.Left+rng.NextDouble()*(work.Width-W),b=work.Bottom-H;
        switch(intent){
            case Intent.Meditate:Select(Pose.Meditation,12);break;
            case Intent.Sleep:Select(Pose.Sleep,6);break;
            case Intent.Greet:Select(Pose.Talking,2);break;
            case Intent.Assist:Select(Pose.Working,7);break;
            case Intent.Rest:Select(Pose.Idle,5);break;
            case Intent.Study:Select(Pose.Thinking,1.8);break;
            case Intent.Visit:Explore();break;
            case Intent.Perch:Edge();break;
            case Intent.Glide:Move(Pose.Fly,a,b,Pose.Meditation);break;
            case Intent.Cursor:CursorTrip();break;
            case Intent.Cast:Select(Pose.Magic,CastSeconds);break;
            default:
                if(Math.Abs(y-b)>20)FallFromEdge();
                else Move(Math.Abs(a-x)>.8*H?Pose.Run:Pose.Walk,a,b,Pose.Landing);
                break;
        }
    }
    void AfterPose(long now,bool inactive){
        if(p.Quiet||inactive){Choose();return;}
        if(perch!=0&&!walkingEdge){Patrol();return;}
        switch(pose){
            case Pose.Thinking:Explore();break;
            case Pose.Angry:Select(Pose.Sad,1.6);break;
            case Pose.Working:Select(Pose.Magic,CastSeconds);break;
            case Pose.Magic:Select(Pose.Happy,1.5);break;
            case Pose.Landing:Select(Pose.Idle,2);break;
            case Pose.Idle when routine.Blink(now):Select(Pose.Blink,.34);break;
            default:Choose();break;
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
            if(active.Width>W && active.Height>100){
                var current=Native.GetForegroundWindow();
                if(foreground!=current||activeSince==0)activeSince=now;
                foreground=current;
            }else activeSince=0;
            var screen=Forms.Screen.FromHandle(handle);
            full=active.Contains(screen.Bounds);
            immersive=full||(!active.IsEmpty&&Forms.Screen.AllScreens.Any(s=>active.Contains(s.Bounds)));
            if((hidden||full)==IsVisible){if(IsVisible)Hide();else Show();}
            string old=reason;
            reason=PreviewActive()?"Xem trước":hidden?"Đã ẩn":full?"Toàn màn hình":locked?"Khóa máy":dark?"Tắt màn hình":asleep?"Ngủ":
                !IsVisible||!Native.Bounds(handle).IntersectsWith(screen.Bounds)?"Ngoài màn hình":
                Native.Covered(handle,Native.Bounds(handle))?"Bị che":"Đang tích lũy";
            var before=Stage.At(p.Total);
            bool up=p.Tick(now,!replayingRealm&&reason=="Đang tích lũy",DateTime.Now);
            if(up||before.Level!=Stage.At(p.Total).Level){
                if(up||reward==null)reward=up?Pose.Breakthrough:Pose.Celebration;
                
                if(!up&&!p.Quiet&&!Testing)tray.ShowBalloonTip(4000,"Tiểu Thanh Y",Stage.At(p.Total).ToString(),Forms.ToolTipIcon.Info);
                Save();
            }
            if(old!=reason||now>=save)Save();
            if(!drag && work!=screen.WorkingArea)Place();
            if(now>=scan&&!reading&&reason=="Đang tích lũy"&&!paused&&!p.Quiet){scan=now+(target==null?16000:2000);ReadIcons();}
            UpdateRealmMenu();
            RefreshProfile();
        }
        var dt=Math.Clamp((now-frame)/1000d,0,.1);frame=now;
        bool rest=!IsVisible||dark||locked||asleep;
        if(reason!="Đang tích lũy" && pose is (Pose.Breakthrough or Pose.Celebration)){
            if(!replayingRealm)reward=pose;
            Select(Pose.Idle,2);
        }
        if(rest){timer.Interval=TimeSpan.FromMilliseconds(500);return;}
        if(!drag&&reason=="Đang tích lũy"&&reward.HasValue){
            var levelPose=reward.Value;reward=null;Select(levelPose,levelPose==Pose.Breakthrough?BreakthroughSeconds:3);
        }else if(notifyError&&!p.Quiet&&!drag&&!paused&&pose is Pose.Idle or Pose.Thinking){
            notifyError=false;Select(Pose.Error,2);
        }
        if(pose==Pose.Breakthrough&&now>=next){
            if(!replayingRealm&&!p.Quiet&&!Testing)tray.ShowBalloonTip(4000,"Đột phá thành công",Stage.At(p.Total).ToString(),Forms.ToolTipIcon.Info);
            Select(Pose.Happy,2.4);
        }
        if(paused&&pose==Pose.Magic&&now>=next)Select(Pose.Happy,2);
        if(activeSpell is SpellId runningSpell){
            if(!p.Effects.Enabled||hidden||full||drag||locked||asleep||dark||SpellPack.Shared is not SpellPack sp||
               !sp.Spells.TryGetValue(runningSpell.ToString(),out var def)){
                CancelSpell(!drag);
            }else if(now-spellStart>=def.DurationMs){
                CancelSpell(true);
            }
        }
        if(activeSpell==null&&!paused&&!drag){
            Follow(now);
            if(duration>0){
                elapsed+=dt;double f=Math.Min(1,elapsed/duration);
                var u=pose is Pose.Walk or Pose.Run?Route.Ground(f):pose==Pose.Jump?Route.Ease(f):f;
                if(swordTrip){
                    var path=SwordPath.Sample(elapsed,duration);
                    var stage=elapsed<SwordPath.Mount?Pose.Jump:Pose.Fly;
                    if(pose!=stage){
                        pose=stage;
#if NET10_0_OR_GREATER
                        fxDue=0;
#endif
                    }
                    x=startX+(tx-startX)*path.Progress;
                    double baseline=originY+(ty-originY)*path.Progress;
                    double spanRatio=work.Width>0?Math.Abs(tx-startX)/work.Width:0;
                    double lift=flightHeight*(p.Effects.ReduceMotion?.12:Math.Clamp(.34+spanRatio*.55,.34,.85));
                    double room=Math.Max(0,baseline-work.Top);
                    y=baseline-path.Lift*lift*(1-Math.Exp(-room/lift));
                }else{
                    x=startX+(tx-startX)*u;
                    y=originY+(ty-originY)*(pose==Pose.Fall?f*f:u)-(pose==Pose.Jump?Route.Arc(f,Math.Min(H*.28,Math.Min(originY,ty)-work.Top)):0);
                }
                Place();
                if(f>=1){
                    bool landOnIcon=target!=null&&arrival==Pose.Sit;
                    if(swordTrip&&arrival==Pose.Fly)arrival=Pose.Idle;
                    settling=(swordTrip||landOnIcon)&&arrival!=Pose.Landing;
                    pose=settling?Pose.Landing:arrival;
                    next=now+(settling?(swordTrip?480:arrival==Pose.Sit?140:240):arrival==Pose.Landing?560:5000);
                    swordTrip=false;duration=0;
#if NET10_0_OR_GREATER
                    fxDue=0;
#endif
                }
            }else if(now>=next){
                if(pose==Pose.Landing&&settling){
                    settling=false;pose=arrival;next=now+5000;
                }else AfterPose(now,Native.Inactive());
            }
        }
        long renderTime=Environment.TickCount64;
        double delay=fairy.DrawLive(pose,renderTime/1000d,flip,p.Quiet);
#if NET10_0_OR_GREATER
        delay=Math.Min(delay,Effects(renderTime));
        if(activeSpell!=null)delay=Math.Min(delay,p.Quiet||p.Effects.ReduceMotion?1000d/30:1000d/60);
#endif
        if((duration>0&&!paused)||settling||pose==Pose.Landing||drag)delay=Math.Min(delay,(swordTrip||settling||pose is Pose.Landing or Pose.Walk or Pose.Run)&&!p.Quiet&&!p.Effects.ReduceMotion?15:30);
        if(perch!=0)delay=Math.Min(delay,80);
        if(!paused&&!drag&&duration==0)delay=Math.Min(delay,next-renderTime);
        delay=Math.Min(delay,check-renderTime);
        timer.Interval=TimeSpan.FromMilliseconds(Math.Max(1,delay-(Environment.TickCount64-renderTime)));
    }
    void CheckReactions(){
        // Exercise the same transitions with an active-user sample even on an idle test desktop.
        long now=Environment.TickCount64;
        Select(Pose.Working,7);
        AfterPose(now,false);
        if(pose!=Pose.Magic)throw new InvalidOperationException("Working transition");
        AfterPose(now+(long)(CastSeconds*1000),false);
        if(pose!=Pose.Happy)throw new InvalidOperationException("Magic transition");
        Select(Pose.Angry,2);
        AfterPose(now+4500,false);
        if(pose!=Pose.Sad)throw new InvalidOperationException("Angry transition");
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
#if NET10_0_OR_GREATER
        await CheckEffects();
#endif
        Explore();
        bool found=target!=null;
        if(found){
            long deadline=Environment.TickCount64+8000;
            while(target!=null&&pose!=Pose.Sit&&Environment.TickCount64<deadline)await Task.Delay(30);
            if(target==null||pose!=Pose.Sit)throw new InvalidOperationException("Icon");
        }
        await CheckWindow();
        CheckReactions();
        Move(Pose.Fly,x+50,y-60,Pose.Fly);await Task.Delay(900);
        long observed=p.Total;
        await CheckRewards();
        Select(Pose.Sleep);
        Save();
        if(db.Load().Total!=p.Total)throw new InvalidDataException();
        File.WriteAllText(Path.Combine(Program.Folder,"smoke.txt"),$"WPF {Native.Bounds(handle)} | {reason} | {observed}ms | Icons {icons.Length}, landed={found} | window moved, patrolled, closed | active reactions, synthetic realm, deferred reward, checkpoint OK");
        Save();
    }
}
