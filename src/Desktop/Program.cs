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
    readonly IWallpaperEngine wallpaperEngine=CreateDefaultWallpaperEngine();
    static IWallpaperEngine CreateDefaultWallpaperEngine(){
        string livelyCu=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Lively Wallpaper","livelycu.exe");
        return File.Exists(livelyCu)?new LivelyWallpaperAdapter(livelyCu):new WorkerWWallpaperEngine();
    }
    readonly WallpaperSyncBridge syncBridge=new();
    readonly SceneManager sceneManager=new();
    readonly SceneEventBus sceneEventBus=new();
    readonly SceneNavigationEngine sceneNav=new();
    readonly SceneSyncEngine sceneSync;
    readonly EnvironmentVfxEngine envVfx;
    readonly WeatherEngine weatherEngine;
    readonly DayNightEngine dayNightEngine;
    readonly PerformanceManager perfManager=new();
    readonly SceneAssetManager sceneAssets=new();
    WallpaperWindow? wallpaperWin;
    SceneEditorWindow? sceneEditorWin;
    SceneDefinition? activeScene;
    bool wallpaperAutoPaused,freeDesktopMode;
    long lastWallpaperSyncMs;
    double sceneNormX=0.52,sceneNormY=0.79;
    readonly DispatcherTimer timer=new(DispatcherPriority.Render);
    readonly Forms.NotifyIcon tray=new();
    readonly Random rng=new();
    nint handle,power;
    bool paused,through,appliedThrough,drag,hidden,locked,asleep,dark,full,reading;
    string reason="Đang kiểm tra";
    long check,save,scan,next,frame;
    Pose pose=Pose.Idle;
    IconSpot[] icons=[];
    RectI work,active;
    double x,y,tx,ty,originY,startX,elapsed,duration;
    bool flip,immersive,previewing,exiting;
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
    long spellStart;
    double spellNextFrameMs;
    readonly SpellPlaybackClock spellClock=new();
    int spellSoundWave;
    readonly SpellCooldowns spellCooldowns=new();
    Pose spellReturnPose=Pose.Idle;
    bool wasRestingForAudio;
    long lastPoseAmbienceMs;
#if NET10_0_OR_GREATER
    ProductivityData prod=null!;
    SpeechBubble? bubble;
    FocusWindow? focusWin;
    NotesWindow? notesWin;
    AlarmWindow? alarmWin;
    AlarmRingingWindow? ringWin;
    CalendarWindow? calWin;
    TasksWindow? tasksWin;
    JournalWindow? journalWin;
    ComboStudioWindow? comboWin;
    ImmortalMenu? ctxMenu;
    Window? pinnedPanel;
    double pinnedOffsetX,pinnedOffsetY;
    bool syncingPanelPair;
    readonly HashSet<Window> hookedPanels=new();
    long bubbleUntil,customPoseUntil,snoozeUntil,nextBellSound,lastPanelActivityAt;
    string lastAlarmMinute="",bubbleText="";
    bool focusActive,bellPatrolling;
    double bellMinX,bellMaxX;
    ComboSequence? activeCombo;
    int comboStepIndex=-1;
    long comboStepStart,comboStepEnd;
#endif
    const double CastSeconds=6, BreakthroughSeconds=8;
    public Pet(Store storage)
    {
        sceneSync=new SceneSyncEngine(sceneEventBus);
        envVfx=new EnvironmentVfxEngine(sceneEventBus);
        weatherEngine=new WeatherEngine(sceneEventBus);
        dayNightEngine=new DayNightEngine(sceneEventBus);
        db=storage;p=db.Load();
        p.WindowInteraction??=new();
        p.Audio??=new();
        perfManager.Profile=p.Wallpaper.Performance;
        // On software-rendered adapters (RenderCapability.Tier < 2), cap FPS to prevent CPU saturation
        bool softwareGpu=(RenderCapability.Tier>>16)<2;
        perfManager.PreferredFpsCap=softwareGpu?Math.Min(p.Wallpaper.FpsCap,24):p.Wallpaper.FpsCap;
#if NET10_0_OR_GREATER
        p.Effects??=new();
        IsVisibleChanged+=(_,_)=>{if(!IsVisible)StopEffects();};
        Closed+=(_,_)=>{
            below?.Close();above?.Close();
            bubble?.Close();focusWin?.Close();notesWin?.Close();alarmWin?.Close();ringWin?.Close();calWin?.Close();comboWin?.Close();wallpaperWin?.Close();sceneEditorWin?.Close();ctxMenu?.Close();
        };
        _=VfxPack.Reload();
        _=SpellPack.Reload();
        prod=db.LoadProductivity(DateTime.Today);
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
            AudioManager.Shared.TestingMuted=Testing;
            AudioManager.Shared.Initialize(p.Audio);
            if(!Testing){
                AudioManager.Shared.PlayStartup();
                SyncAmbience(force:true);
            }
            Assets.Shared.SetDisplayHeight(H);
            Assets.Shared.Changed+=OnAssetsChanged;
            Assets.Shared.Start();
            if(!Testing){
                sceneManager.Reload();
                try{syncBridge.Start();}catch(Exception ex){Program.Log(ex);}
                if(p.Wallpaper.Enabled && p.Wallpaper.AutoStartWithApp)
                    _=SyncWallpaperLifecycleAsync();
            }
#endif
            timer.Tick+=Tick;timer.Interval=TimeSpan.FromMilliseconds(33);timer.Start();
        };
        fairy.View.MouseLeftButtonDown+=(_,e)=>{
            if(e.ClickCount==2){Profile();return;}
            if(pose==Pose.Breakthrough)return;
            if(pose==Pose.Celebration)reward=pose;
            StopBellPatrol(false);
            StopCombo(false);
            drag=true;Select(Pose.Dragged,10);
            var a=Forms.Cursor.Position;startX=a.X-x;originY=a.Y-y;
            fairy.View.CaptureMouse();
        };
        fairy.View.MouseMove+=(_,_)=>{
            if(!drag)return;
            var a=Forms.Cursor.Position;x=a.X-startX;y=a.Y-originY;Place();
#if NET10_0_OR_GREATER
            SyncPinnedPanelFromPet();
#endif
        };
        fairy.View.MouseLeftButtonUp+=(_,_)=>fairy.View.ReleaseMouseCapture();
        fairy.View.LostMouseCapture+=(_,_)=>{drag=false;
#if NET10_0_OR_GREATER
            if(p.Wallpaper.Enabled && activeScene!=null && !Testing){
                var wb=GetWallpaperBounds();
                var (nx,ny)=SceneNavigationEngine.ToNormalizedCoordinates(x,y,wb.Left,wb.Top,wb.Width,wb.Height,W,H);
                if(sceneNav.IsDraggedOutOfScene(activeScene,nx,ny)){
                    freeDesktopMode=true;
                    ShowBubble("Chuyển sang chế độ Desktop tự do.",3);
                }else{
                    freeDesktopMode=false;
                    sceneNormX=nx;sceneNormY=ny;
                }
            }
#endif
            bool impatient=!p.Quiet&&routine.Impatient(Environment.TickCount64);
            Select(impatient?Pose.Angry:Pose.Happy,2);Save();};
        fairy.View.MouseRightButtonUp+=(_,_)=>ShowContextMenu();
        Closed+=(_,_)=>{
            #if NET10_0_OR_GREATER
            AudioManager.Shared.Dispose();
            Assets.Shared.Changed-=OnAssetsChanged;
            envVfx.Dispose();
            syncBridge.Dispose();
            wallpaperEngine.Dispose();
#endif
            timer.Stop();SystemEvents.SessionSwitch-=Session;SystemEvents.PowerModeChanged-=Power;
            if(power!=0)Native.UnregisterPowerSettingNotification(power);
            tray.Visible=false;tray.Dispose();Save();
        };
    }
    async void RequestExit(){
        if(exiting)return;
        exiting=true;
        timer.Stop();
        Hide();
        tray.Visible=false;
#if NET10_0_OR_GREATER
        if(!Testing && p.Wallpaper.Enabled && p.Wallpaper.RestoreOriginalOnDisable){
            using var cts=new CancellationTokenSource(2500);
            try{await wallpaperEngine.RestoreOriginalAsync(cts.Token);}catch(Exception ex){Program.Log(ex);}
        }
#endif
        Close();
        Application.Current?.Shutdown();
    }
    #if NET10_0_OR_GREATER
    void OnAssetsChanged()=>notifyError=Assets.Shared.LoadFailed;
#endif
    void SyncClickThrough(){
        bool effective=through||(p.WindowInteraction.Enabled&&p.WindowInteraction.ClickThroughWhileWorking&&(perch!=0||focusActive)&&!drag);
        if(effective==appliedThrough)return;
        appliedThrough=effective;
        Native.Style(handle,effective);
    }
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
        work=Forms.Screen.FromPoint(new((int)Math.Round(x+W/2),(int)Math.Round(y+H/2))).WorkingArea;
        x=Math.Clamp(x,work.Left,Math.Max(work.Left,work.Right-W));
        y=Math.Clamp(y,work.Top,Math.Max(work.Top,work.Bottom-H));
        SetWindowPos(handle,0,(int)Math.Round(x),(int)Math.Round(y),0,0,21);
    }
    long motionStamp;
    bool vsyncHooked;
    void SyncVsyncLoop(bool want){
        if(want==vsyncHooked)return;
        vsyncHooked=want;
        if(want)CompositionTarget.Rendering+=OnVsyncRendering;
        else CompositionTarget.Rendering-=OnVsyncRendering;
    }
    void OnVsyncRendering(object? sender,EventArgs e){
        if(!vsyncHooked)return;
        Tick(sender,e);
    }
    void Select(Pose state,double seconds=5){
        Pose prevPose=pose;
        CancelSpell(false);
        ClearCustomPose();
        if(state!=Pose.RunBell)bellPatrolling=false;
        replayRealm=0;
        if(timer.IsEnabled)timer.Interval=TimeSpan.FromMilliseconds(1);
#if NET10_0_OR_GREATER
        if(pose==state&&state==Pose.Magic)StopEffects();
        fxDue=0;
        (fairy as CharacterRenderer)?.SetPinnedFrame(null);
        PlayPoseTransitionAudio(prevPose,state);
        TriggerShortPoseAmbience(state);
#endif
        swordTrip=settling=false;
        Detach();pose=state;next=Environment.TickCount64+(long)(seconds*1000);duration=0;
    }
    void Move(Pose state,double a,double b,Pose end){
        Pose prevPose=pose;
        CancelSpell(false);
        ClearCustomPose();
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
#if NET10_0_OR_GREATER
        if(prevPose==Pose.Meditation&&state!=Pose.Meditation)AudioManager.Shared.Play("cultivation_end");
        TriggerShortPoseAmbience(swordTrip?Pose.Fly:state);
#endif
        Detach();startX=x;originY=y;tx=a;ty=b;flip=a<x;arrival=end;elapsed=0;
        duration=swordTrip?SwordPath.Duration(distance,H):state==Pose.Jump
            ?Math.Clamp(distance/H*.55,.45,.68)
            :state is Pose.Walk or Pose.Run
                ?Math.Clamp(distance/(H*(state==Pose.Walk?.42:1.2)),.38,7)
                :Math.Clamp(distance/230,.5,7);
        pose=state;
    }
#if NET10_0_OR_GREATER
    void PlayPoseTransitionAudio(Pose from,Pose to){
        if(Testing||p.Quiet)return;
        if(from==Pose.Meditation&&to is not (Pose.Meditation or Pose.Breakthrough or Pose.Celebration))
            AudioManager.Shared.Play("cultivation_end");
        if(from==to)return;
        switch(to){
            case Pose.Meditation:AudioManager.Shared.Play("cultivation_start");break;
            case Pose.Sit:AudioManager.Shared.Play("lotus_bloom");break;
            case Pose.Breakthrough:AudioManager.Shared.Play("breakthrough");break;
            case Pose.Celebration:AudioManager.Shared.Play("level_up");break;
            case Pose.CastHandSeal:AudioManager.Shared.Play("cultivation_start");break;
            case Pose.SummonSword:AudioManager.Shared.Play("sword_qi");break;
            case Pose.Error:AudioManager.Shared.PlayError();break;
        }
    }
    internal void SyncAmbience(bool force=false){
        if(Testing)return;
        if(!IsVisible||dark||locked||asleep){
            AudioManager.Shared.SetAmbience(null,0.5);
            return;
        }
        bool isNight=DateTime.Now.Hour>=20||DateTime.Now.Hour<5;
        bool sceneActive=p.Wallpaper.Enabled&&activeScene!=null&&!freeDesktopMode;
        string? target=AudioSceneMapper.ResolveAmbienceEvent(activeScene?.Id,isCultivating:false,isNight,sceneActive);
        if(force||!string.Equals(target,AudioManager.Shared.CurrentAmbienceEvent,StringComparison.OrdinalIgnoreCase))
            AudioManager.Shared.SetAmbience(target,1.5,autoStopAfterSeconds:15);
    }
    void TriggerShortPoseAmbience(Pose state){
        if(Testing||p.Quiet||!IsVisible||dark||locked||asleep)return;
        if(state is not (Pose.Meditation or Pose.Sit or Pose.Fly or Pose.Walk or Pose.Run))return;
        long now=Environment.TickCount64;
        if(AudioManager.Shared.CurrentAmbienceEvent!=null)return;
        if(lastPoseAmbienceMs>0&&now-lastPoseAmbienceMs<30_000)return;
        bool isNight=DateTime.Now.Hour>=20||DateTime.Now.Hour<5;
        bool isCultivating=state is Pose.Meditation or Pose.Sit;
        bool sceneActive=p.Wallpaper.Enabled&&activeScene!=null&&!freeDesktopMode;
        string? target=AudioSceneMapper.ResolveAmbienceEvent(activeScene?.Id,isCultivating,isNight,sceneActive)
            ??(isNight?"night_cultivation":"immortal_cave");
        lastPoseAmbienceMs=now;
        AudioManager.Shared.SetAmbience(target,1.5,autoStopAfterSeconds:10);
    }
    static System.Windows.Media.Imaging.BitmapSource? LoadStaticSprite(string rel){
        try{
            string path=Path.Combine(Assets.Locate(),rel);
            if(!File.Exists(path))return null;
            using var s=File.OpenRead(path);
            var png=new System.Windows.Media.Imaging.PngBitmapDecoder(s,System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
            var img=png.Frames[0];
            img.Freeze();
            return img;
        }catch{return null;}
    }
    void SaveProd()=>db.SaveProductivity(prod);
    void SyncThemeMode()=>ImmortalUi.UseOpaqueFallback=p.Effects.ReduceMotion||!p.Effects.Enabled;
    double BubbleHeadTopRatio()=>pose==Pose.PeekWindow?0.42:0.22;
    void ShowBubble(string text,double seconds=4,bool allowInFocus=false){
        if(hidden||full||p.Quiet||(focusActive&&!allowInFocus))return;
        AudioManager.Shared.PlayNotification();
        bubble??=new();
        bubbleText=text;
        bubbleUntil=Environment.TickCount64+(long)(seconds*1000);
        bubble.ShowMessage(text,new Rect(x,y,W,H),!flip,BubbleHeadTopRatio(),new Rect(work.Left,work.Top,work.Width,work.Height),Topmost,handle);
    }
    void ClearCustomPose(){
        if(customPoseUntil==0)return;
        customPoseUntil=0;
        if(activeSpell==null){
            (fairy as CharacterRenderer)?.SetSpellPose(null);
            (fairy as CharacterRenderer)?.SetPinnedFrame(null);
        }
    }
    void ShowCustomPose(System.Windows.Media.Imaging.BitmapSource? img,double seconds){
        if(img==null||activeSpell!=null)return;
        (fairy as CharacterRenderer)?.SetSpellPose(img);
        customPoseUntil=Environment.TickCount64+(long)(seconds*1000);
    }
    bool HasOpenCompanionPanel()=>
        new Window?[]{focusWin,notesWin,alarmWin,calWin,tasksWin,journalWin,comboWin,interactionWin,panel}.Any(w=>w?.IsVisible==true);
    void HookPanelActivity(Window w){
        if(!hookedPanels.Add(w))return;
        void Bump(object? s,EventArgs e){
            long now=Environment.TickCount64;
            if(now-lastPanelActivityAt<1200)return;
            lastPanelActivityAt=now;
            BeginPanelNoteTaking(w);
        }
        w.PreviewMouseDown+=Bump;
        w.PreviewKeyDown+=Bump;
        w.PreviewTextInput+=Bump;
        w.Activated+=(_,_)=>BeginPanelNoteTaking(w);
        w.LocationChanged+=(_,_)=>SyncPetFromPinnedPanel(w);
        w.IsVisibleChanged+=(_,_)=>{
            if(!w.IsVisible&&ReferenceEquals(pinnedPanel,w))pinnedPanel=null;
        };
        w.Closed+=(_,_)=>{
            if(ReferenceEquals(pinnedPanel,w))pinnedPanel=null;
            hookedPanels.Remove(w);
        };
    }
    void SyncPetFromPinnedPanel(Window w){
        if(syncingPanelPair||!ReferenceEquals(pinnedPanel,w)||!w.IsVisible||drag||Testing)return;
        syncingPanelPair=true;
        try{
            var dpi=VisualTreeHelper.GetDpi(this);
            x=w.Left*dpi.DpiScaleX+pinnedOffsetX;
            y=w.Top*dpi.DpiScaleY+pinnedOffsetY;
            Place();
        }finally{syncingPanelPair=false;}
    }
    void SyncPinnedPanelFromPet(){
        if(syncingPanelPair||pinnedPanel is not Window w||!w.IsVisible||Testing)return;
        syncingPanelPair=true;
        try{
            var dpi=VisualTreeHelper.GetDpi(this);
            double pw=w.ActualWidth>0?w.ActualWidth:(w.Width>0?w.Width:400);
            double ph=w.ActualHeight>0?w.ActualHeight:(w.Height>0?w.Height:545);
            double waLeft=work.Left/dpi.DpiScaleX,waTop=work.Top/dpi.DpiScaleY;
            double waRight=work.Right/dpi.DpiScaleX,waBottom=work.Bottom/dpi.DpiScaleY;
            w.Left=Math.Clamp((x-pinnedOffsetX)/dpi.DpiScaleX,waLeft,Math.Max(waLeft,waRight-pw));
            w.Top=Math.Clamp((y-pinnedOffsetY)/dpi.DpiScaleY,waTop,Math.Max(waTop,waBottom-ph));
        }finally{syncingPanelPair=false;}
    }
    void BeginPanelNoteTaking(Window? w=null){
        if(activeSpell!=null||bellPatrolling||focusActive||drag||paused||Testing)return;
        if(w!=null&&w.IsVisible){
            var dpi=VisualTreeHelper.GetDpi(this);
            double petCenterDip=(x+W/2)/dpi.DpiScaleX;
            double panelCenterDip=w.Left+(w.ActualWidth>0?w.ActualWidth:(w.Width>0?w.Width:400))/2;
            flip=panelCenterDip<petCenterDip;
        }
        if(pose==Pose.WriteNotes){
            next=Environment.TickCount64+8000;
            return;
        }
        Select(Pose.WriteNotes,8);
    }
    void ShowPanelNearPet(Window w, string panelKey, bool castPose = true)
    {
        if (w.WindowState == WindowState.Minimized) w.WindowState = WindowState.Normal;
        w.Topmost = Topmost;
        HookPanelActivity(w);
        ImmortalUi.PositionNearMascot(w, x, x + W, y, y + H, new Rect(work.Left, work.Top, work.Width, work.Height), null);
        var dpi = VisualTreeHelper.GetDpi(this);
        double petCenterDip = (x + W / 2) / dpi.DpiScaleX;
        double panelCenterDip = w.Left + (w.Width > 0 ? w.Width : 400) / 2;
        flip = panelCenterDip < petCenterDip;
        pinnedPanel = w;
        pinnedOffsetX = x - w.Left * dpi.DpiScaleX;
        pinnedOffsetY = y - w.Top * dpi.DpiScaleY;
        w.Show();
        w.Activate();
        ImmortalUi.PlayOpenEffect(w);
        if (!focusActive && !bellPatrolling && activeSpell == null)
        {
            BeginPanelNoteTaking(w);
            fxDue = 0;
        }
        if (timer.IsEnabled) timer.Interval = TimeSpan.FromMilliseconds(1);
    }
    void OpenFocus(){
        SyncThemeMode();
        focusWin??=CreateFocusWindow();
        ShowPanelNearPet(focusWin,"focus");
    }
    FocusWindow CreateFocusWindow(){
        var fw=new FocusWindow{Topmost=Topmost};
        fw.RunningChanged+=run=>{
            focusActive=run;
            if(run){Select(Pose.Meditation,1500);ShowBubble("Thanh Y sẽ giữ yên lặng để đạo hữu tập trung.",4.5,allowInFocus:true);}
            else if(pose==Pose.Meditation){Select(Pose.Idle,3);}
        };
        fw.SessionCompleted+=(sessionId,mins,pts)=>{
            focusActive=false;
            if(prod.TryCompleteFocusSession(sessionId,mins,pts,DateTime.Today)){
                SaveProd();
                journalWin?.Render();
                AudioManager.Shared.Play("achievement");
                Select(Pose.Happy,3);
                ShowBubble($"Hoan hô! Đạo hữu thật lợi hại! +{pts} Linh lực!",5,allowInFocus:true);
            }
        };
        return fw;
    }
    void OpenNotes(){
        SyncThemeMode();
        if(notesWin==null){
            notesWin=new NotesWindow(prod,SaveProd){Topmost=Topmost};
            notesWin.NoteTyping+=()=>{
                if(activeSpell==null&&!focusActive&&!bellPatrolling){
                    Select(Pose.WriteNotes,4.5);
                }
            };
            notesWin.NoteSaved+=()=>{
                AudioManager.Shared.PlaySuccess();
                if(activeSpell==null&&!focusActive&&!bellPatrolling){
                    Select(Pose.WriteNotes,2.2);
                    (fairy as CharacterRenderer)?.SetPinnedFrame(3);
                    customPoseUntil=Environment.TickCount64+2000;
                    ShowBubble("Đã khắc vào ngọc giản!",3);
                }
            };
            notesWin.NoteSaveFailed+=err=>{
                AudioManager.Shared.PlayError();
                if(activeSpell==null&&!bellPatrolling){
                    Select(Pose.Error,2.5);
                    ShowBubble("Lưu ghi chú chưa thành công.",3.5);
                }
            };
        }
        ShowPanelNearPet(notesWin,"notes",castPose:false);
        if(activeSpell==null&&!focusActive&&!bellPatrolling){
            Select(Pose.WriteNotes,4.5);
            ShowBubble("Thanh Y đang chép lại cơ duyên hôm nay cùng đạo hữu!",3.5);
        }
    }
    void OpenAlarms(){
        SyncThemeMode();
        alarmWin??=CreateAlarmWindow();
        alarmWin.SetQuietStatus(p.Quiet,CheckMissedAlarms());
        alarmWin.Render();
        ShowPanelNearPet(alarmWin,"alarm");
    }
    AlarmWindow CreateAlarmWindow(){
        var aw=new AlarmWindow(prod,SaveProd){Topmost=Topmost};
        aw.TestRing+=RingAlarm;
        return aw;
    }
    void OpenCalendar(){
        SyncThemeMode();
        if(calWin==null){
            calWin=new CalendarWindow(prod,SaveProd){Topmost=Topmost};
            calWin.ScheduleChanged+=()=>{
                if(activeSpell==null&&!focusActive&&!bellPatrolling)TriggerReadCalendar(true);
            };
            calWin.TasksChanged+=()=>tasksWin?.Render();
            calWin.TaskRewarded+=_=>{
                journalWin?.Render();
                AudioManager.Shared.Play("spirit_collect");
                Select(Pose.Happy,2.5);
                ShowBubble("Hoàn thành việc! +5 Linh lực.",3.5);
            };
        }
        calWin.Render();
        ShowPanelNearPet(calWin,"calendar",castPose:false);
        if(activeSpell==null&&!focusActive&&!bellPatrolling)TriggerReadCalendar(false);
    }
    void TriggerReadCalendar(bool updated){
        BeginPanelNoteTaking(calWin);
        if(updated){
            (fairy as CharacterRenderer)?.SetPinnedFrame(3);
            customPoseUntil=Environment.TickCount64+2000;
        }
        string msg=CalendarSummaryHelper.BuildTodayBubbleMessage(prod.Schedules,DateTime.Now,updated);
        ShowBubble(msg,4.5);
    }
    void OpenComboStudio(){
        SyncThemeMode();
        if(comboWin==null){
            comboWin=new ComboStudioWindow(prod,SaveProd){Topmost=Topmost};
            comboWin.PlayComboRequested+=seq=>StartCombo(seq);
        }
        comboWin.Render();
        ShowPanelNearPet(comboWin,"combo",castPose:false);
    }
    void OpenWallpaperSettings(){
        SyncThemeMode();
        if(wallpaperWin==null){
            sceneManager.Reload();
            wallpaperWin=new WallpaperWindow(wallpaperEngine,syncBridge,sceneManager,weatherEngine,dayNightEngine,perfManager,OpenSceneEditor,vis=>{hidden=!vis;if(hidden)Hide();else if(!full)Show();ResetClock();},Stage.At(p.Total).Index,p.Wallpaper,Save,SyncWallpaperLifecycleAsync){Topmost=Topmost};
            wallpaperWin.Closed+=(_,_)=>wallpaperWin=null;
        }
        wallpaperWin.RebuildLibrary();
        wallpaperWin.UpdateLabels();
        ShowPanelNearPet(wallpaperWin,"wallpaper",castPose:false);
    }
    void OpenSceneEditor(){
        SyncThemeMode();
        if(sceneEditorWin==null){
            sceneEditorWin=new SceneEditorWindow(sceneManager,async id=>{
                p.Wallpaper.ActiveSceneId=id;
                p.Wallpaper.ActiveSourcePath=sceneManager.Find(id)?.DirectoryPath??"";
                p.Wallpaper.Enabled=true;
                Save();
                await SyncWallpaperLifecycleAsync();
                wallpaperWin?.RebuildLibrary();
                wallpaperWin?.UpdateLabels();
            }){Topmost=Topmost};
            sceneEditorWin.Closed+=(_,_)=>sceneEditorWin=null;
        }
        ShowPanelNearPet(sceneEditorWin,"scene-editor",castPose:false);
    }
    async Task SyncWallpaperLifecycleAsync(){
        if(Testing)return;
        if(!p.Wallpaper.Enabled){
            if(p.Wallpaper.RestoreOriginalOnDisable)
                await wallpaperEngine.RestoreOriginalAsync();
            else
                await wallpaperEngine.CloseWallpaperAsync();
            wallpaperAutoPaused=false;
            SyncAmbience();
            return;
        }
        string target=p.Wallpaper.ActiveSourcePath;
        if(string.IsNullOrWhiteSpace(target)||(!File.Exists(target)&&!Directory.Exists(target))){
            var defaultMp4=SceneManager.LocateDefaultWallpaperMp4();
            if(defaultMp4!=null){
                target=defaultMp4;
                p.Wallpaper.ActiveSceneId="thanh-van-tien-dao";
                p.Wallpaper.ActiveSourcePath=target;
            }else{
                var entry=sceneManager.Find(p.Wallpaper.ActiveSceneId)??sceneManager.Scenes.FirstOrDefault();
                if(entry!=null){
                    target=entry.DirectoryPath;
                    p.Wallpaper.ActiveSceneId=entry.Definition.Id;
                    p.Wallpaper.ActiveSourcePath=target;
                }
            }
        }
        RefreshActiveScene();
        if(!string.IsNullOrWhiteSpace(target)){
            if(Directory.Exists(target) && File.Exists(Path.Combine(target,"index.html"))){
                syncBridge.WriteSceneConfigJs(target);
                sceneAssets.MarkActive(p.Wallpaper.ActiveSceneId);
            }
            await wallpaperEngine.ApplyAsync(target,p.Wallpaper.TargetMonitorIndex,p.Wallpaper.Layout);
            await wallpaperEngine.SetVolumeAsync(p.Wallpaper.Volume);
        }else{
            sceneAssets.ReleaseAll();
        }
    }
    bool IsSceneNavigationActive=>p.Wallpaper.Enabled&&activeScene!=null&&!freeDesktopMode&&!Testing;
    void RefreshActiveScene(){
        string sceneId=p.Wallpaper.ActiveSceneId;
        if(!string.IsNullOrWhiteSpace(p.Wallpaper.ActiveSourcePath) &&
           string.Equals(System.IO.Path.GetFileNameWithoutExtension(p.Wallpaper.ActiveSourcePath),"Tieu-Thanh-Y-Dao-Vien-Da-Toa",StringComparison.OrdinalIgnoreCase)){
            sceneId="thanh-van-tien-dao";
            p.Wallpaper.ActiveSceneId=sceneId;
        }
        var entry=sceneManager.Find(sceneId);
        activeScene=entry?.Definition;
        if(activeScene==null)return;
        freeDesktopMode=false;
        sceneEventBus.Publish(new SceneChangedEvent(activeScene.Id,activeScene.Name,Environment.TickCount64));
        var wb=GetWallpaperBounds();
        var (curNx,curNy)=SceneNavigationEngine.ToNormalizedCoordinates(x,y,wb.Left,wb.Top,wb.Width,wb.Height,W,H);
        var nearest=sceneNav.ClampToNearestWalkable(activeScene,curNx,curNy);
        sceneNormX=nearest.X;sceneNormY=nearest.Y;
        (x,y)=SceneNavigationEngine.ToScreenCoordinates(sceneNormX,sceneNormY,wb.Left,wb.Top,wb.Width,wb.Height,W,H);
        Place();
        // Trigger an immediate walk/fly inside the newly applied scene so the user sees Thanh Y move right away
        if(p.Wallpaper.Enabled && !paused && !drag && !Testing)
            ChooseInScene(activeScene,Intent.Roam);
        SyncAmbience();
    }
    void UpdateWallpaperPlaybackAndSync(long now,bool isFullscreen){
        if(Testing||!p.Wallpaper.Enabled||!wallpaperEngine.IsRunning)return;
        // Quiet casts use the same render budget as the standalone spell
        // preview. Keep the current wallpaper frame and resume after the cast.
        bool shouldPause=(p.Wallpaper.PauseOnFullscreen && isFullscreen)
            ||(p.Wallpaper.PauseWhenDesktopHidden && (locked||dark||asleep))
            ||(wallpaperWin?.IsVisible==true||sceneEditorWin?.IsVisible==true)
            ||(p.Quiet&&activeSpell!=null);
        bool pauseChanged=shouldPause!=wallpaperAutoPaused;
        if(shouldPause && !wallpaperAutoPaused){
            wallpaperAutoPaused=true;
            _=wallpaperEngine.PauseAsync();
        }else if(!shouldPause && wallpaperAutoPaused){
            wallpaperAutoPaused=false;
            _=wallpaperEngine.ResumeAsync();
        }
        if(pauseChanged||now-lastWallpaperSyncMs>=33){
            lastWallpaperSyncMs=now;
            var scr=Forms.Screen.FromHandle(handle);
            var wb=scr.Bounds;
            var (nx,ny)=SceneNavigationEngine.ToNormalizedCoordinates(x,y,wb.Left,wb.Top,wb.Width,wb.Height,W,H);
            if(IsSceneNavigationActive && !drag){sceneNormX=nx;sceneNormY=ny;}
            double vx=duration>0?(tx-startX)/Math.Max(0.1,duration):0;
            double vy=duration>0?(ty-originY)/Math.Max(0.1,duration):0;
            var syncState=sceneSync.Update(
                now,pose.ToString(),x,y,nx,ny,vx,vy,flip,
                Array.IndexOf(Forms.Screen.AllScreens,scr)+1,scr.Bounds.Width,scr.Bounds.Height,
                p.Total,activeSpell?.ToString(),activeSpell!=null?now-spellClock.ElapsedMs:spellStart,2.4,shouldPause||paused);
            if(syncBridge.IsListening && syncBridge.ConnectedClientCount>0)
                _=syncBridge.BroadcastAsync(SceneSyncEngine.ToPacket(syncState));
        }
    }
    void OpenTasks(){
        SyncThemeMode();
        if(tasksWin==null){
            tasksWin=new TasksWindow(prod,SaveProd){Topmost=Topmost};
            tasksWin.TasksChanged+=()=>calWin?.Render();
            tasksWin.ScheduleChanged+=()=>calWin?.Render();
            tasksWin.TaskRewarded+=_=>{
                journalWin?.Render();
                AudioManager.Shared.Play("spirit_collect");
                Select(Pose.Happy,2.5);
                ShowBubble("Hoàn thành việc! +5 Linh lực.",3.5);
            };
        }
        tasksWin.Render();
        ShowPanelNearPet(tasksWin,"tasks");
    }
    void OpenJournal(){
        SyncThemeMode();
        journalWin??=new JournalWindow(prod,p){Topmost=Topmost};
        journalWin.Render();
        ShowPanelNearPet(journalWin,"journal");
    }
    string? CheckMissedAlarms(){
        var dt=DateTime.Now;
        string todayYmd=dt.ToString("yyyy-MM-dd");
        int bit=1<<(int)dt.DayOfWeek;
        var missed=prod.Alarms.Where(a=>a.Enabled&&a.LastFiredYmd!=todayYmd&&a.LastNotifiedMissedYmd!=todayYmd
            &&(a.DaysMask==0||(a.DaysMask&bit)!=0)
            &&TimeSpan.TryParse(a.Time,out var ts)&&dt.TimeOfDay>ts+TimeSpan.FromMinutes(1)).ToList();
        if(missed.Count==0)return null;
        foreach(var a in missed)a.LastNotifiedMissedYmd=todayYmd;
        SaveProd();
        return $"Đã qua giờ báo thức {string.Join(", ",missed.Select(m=>m.Time))} hôm nay.";
    }
    void StartBellPatrol(double seconds){
        if(hidden||full||drag||locked||asleep||dark)return;
        StopCombo(false);
        Select(Pose.RunBell,seconds);
        bellPatrolling=true;
        double span=Math.Min(work.Width*0.26,3.0*H);
        double leftBound=work.Left;
        double rightBound=Math.Max(leftBound,work.Right-W);
        bellMinX=Math.Clamp(x-span*0.5,leftBound,rightBound);
        bellMaxX=Math.Clamp(bellMinX+span,leftBound,rightBound);
        if(bellMaxX-bellMinX<H*0.5){bellMinX=leftBound;bellMaxX=rightBound;}
        nextBellSound=Environment.TickCount64;
    }
    void StopBellPatrol(bool restoreIdle){
        if(!bellPatrolling)return;
        bellPatrolling=false;
        if(restoreIdle&&pose==Pose.RunBell)Select(Pose.Idle,3);
    }
    void RingAlarm(AlarmItem item){
        ringWin??=CreateRingWindow();
        if(activeSpell==null&&!focusActive)StartBellPatrol(12);
        ShowBubble($"Đến giờ {item.Time}: {item.Label}",10);
        ringWin.Ring(item.Time,item.Label,new Rect(work.Left,work.Top,work.Width,work.Height));
    }
    AlarmRingingWindow CreateRingWindow(){
        var rw=new AlarmRingingWindow{Topmost=Topmost};
        rw.Dismissed+=()=>{StopBellPatrol(true);ClearCustomPose();bubble?.Hide();};
        rw.Snoozed+=()=>{
            StopBellPatrol(true);
            ClearCustomPose();
            snoozeUntil=Environment.TickCount64+5*60*1000;
            ShowBubble("Mình sẽ nhắc lại sau 5 phút.",3.5);
        };
        return rw;
    }
    void CheckAlarms(long now){
        var dt=DateTime.Now;
        string hhmm=dt.ToString("HH:mm");
        string todayYmd=dt.ToString("yyyy-MM-dd");
        if(snoozeUntil>0&&now>=snoozeUntil){
            snoozeUntil=0;
            RingAlarm(new AlarmItem{Time=hhmm,Label="Nhắc lại sau 5 phút"});
            return;
        }
        if(hhmm==lastAlarmMinute)return;
        lastAlarmMinute=hhmm;
        int bit=1<<(int)dt.DayOfWeek;
        var due=prod.Alarms.FirstOrDefault(a=>a.Enabled&&a.Time==hhmm&&a.LastFiredYmd!=todayYmd&&(a.DaysMask==0||(a.DaysMask&bit)!=0));
        if(due!=null){
            due.LastFiredYmd=todayYmd;
            if(due.DaysMask==0)due.Enabled=false;
            SaveProd();
            alarmWin?.Render();
            RingAlarm(due);
            return;
        }
        var rem=prod.Schedules.FirstOrDefault(s=>s.DateYmd==todayYmd&&s.ReminderTime==hhmm&&s.LastRemindedYmd!=todayYmd);
        if(rem!=null){
            rem.LastRemindedYmd=todayYmd;
            SaveProd();
            string label=string.Equals(rem.ReminderTime,rem.Time,StringComparison.Ordinal)
                ? $"Lịch: {rem.Title}"
                : $"Nhắc lịch ({rem.Time}): {rem.Title}";
            RingAlarm(new AlarmItem{Time=hhmm,Label=label});
            return;
        }
        if(!bellPatrolling&&!focusActive&&activeSpell==null&&activeCombo==null){
            var ctx=new ComboTriggerContext(dt,now,Native.Inactive(),false,false,rng.Next(100));
            var dueCombo=ComboStudioIntegration.EvaluateAutoTriggers(prod.Combos,ctx);
            if(dueCombo!=null){
                dueCombo.LastRunYmd=todayYmd;
                dueCombo.LastTriggeredMs=now;
                SaveProd();
                StartCombo(dueCombo);
            }
        }
    }
    void StartCombo(ComboSequence seq){
        if(seq.Steps.Count==0||hidden||full||drag||locked||asleep||dark||bellPatrolling)return;
        activeCombo=seq;
        comboStepIndex=-1;
        comboStepEnd=Environment.TickCount64;
        AdvanceCombo(comboStepEnd);
    }
    void StopCombo(bool restoreIdle){
        if(activeCombo==null)return;
        activeCombo=null;
        comboStepIndex=-1;
        if(restoreIdle&&activeSpell==null&&!bellPatrolling)Select(Pose.Idle,3);
    }
    void AdvanceCombo(long now){
        if(activeCombo==null||activeSpell!=null)return;
        comboStepIndex++;
        if(comboStepIndex>=activeCombo.Steps.Count){
            StopCombo(true);
            return;
        }
        var step=ActionRegistry.Normalize(activeCombo.Steps[comboStepIndex]);
        bool isSpell=Enum.TryParse<SpellId>(step.ActionId,true,out var spId);
        if(isSpell&&!Testing){
            long wait=spellCooldowns.RemainingMs(spId,now);
            if(wait>0){
                // Preserve the ordered combo step and retry when this spell is ready.
                comboStepIndex--;
                comboStepEnd=now+wait;
                Select(Pose.Idle,wait/1000d);
                return;
            }
        }
        comboStepStart=now;
        long scaledMs=(long)Math.Max(250,step.DurationMs/step.Speed);
        comboStepEnd=now+scaledMs;
        if(!string.IsNullOrWhiteSpace(step.SoundEffect)&&!string.Equals(step.SoundEffect,"None",StringComparison.OrdinalIgnoreCase))
            AudioManager.Shared.Play(step.SoundEffect);
        if(isSpell){
            if(!CastSpell(spId,true))AdvanceCombo(now);
            return;
        }
        if(Enum.TryParse<Pose>(step.ActionId,true,out var pId)){
            double sec=scaledMs/1000d;
            if(pId is Pose.Walk or Pose.Run or Pose.Fly){
                double dist=step.RangeH*H;
                double targetX=flip?Math.Max(work.Left,x-dist):Math.Min(work.Right-W,x+dist);
                if(Math.Abs(targetX-x)<H*0.25)targetX=x>work.Left+work.Width/2?Math.Max(work.Left,x-dist):Math.Min(work.Right-W,x+dist);
                double targetY=work.Bottom-H;
                if(IsSceneNavigationActive && activeScene!=null){
                    var wb=GetWallpaperBounds();
                    var (curNx,curNy)=SceneNavigationEngine.ToNormalizedCoordinates(targetX,y,wb.Left,wb.Top,wb.Width,wb.Height,W,H);
                    var nearest=sceneNav.ClampToNearestWalkable(activeScene,curNx,curNy);
                    (targetX,targetY)=SceneNavigationEngine.ToScreenCoordinates(nearest.X,nearest.Y,wb.Left,wb.Top,wb.Width,wb.Height,W,H);
                }
                Move(pId,targetX,targetY,Pose.Idle);
            }else if(pId==Pose.RunBell){
                StartBellPatrol(sec);
            }else{
                Select(pId,sec);
            }
        }else{
            AdvanceCombo(now);
        }
    }
#endif
    internal static int SpellRealm(SpellId id)=>id switch{
        SpellId.WanJian=>0, // Luyện Khí
        SpellId.ZiXiao=>1,  // Trúc Cơ
        SpellId.FaXiang=>3, // Nguyên Anh
        _=>0
    };
    bool CanCastSpell(SpellId id,long now,bool bypassRealm=false){
        if(SpellPack.Shared is not SpellPack pack||!pack.Spells.ContainsKey(id.ToString()))return false;
        if(!p.Effects.Enabled||hidden||full||drag||locked||asleep||dark||activeSpell!=null)return false;
        if(Testing)return true;
        return (bypassRealm||Stage.At(p.Total).Index>=SpellRealm(id))&&spellCooldowns.IsReady(id,now);
    }
    internal bool CastSpell(SpellId id,bool bypassRealm=false){
        long now=Environment.TickCount64;
        if(!CanCastSpell(id,now,bypassRealm))return false;
        if(SpellPack.Shared is not SpellPack sp||!sp.Spells.TryGetValue(id.ToString(),out var def))return false;
        if(id==SpellId.BingJing){
            double leftSpace=x+W/2-work.Left,rightSpace=work.Right-(x+W/2);
            flip=BingJing23.ChooseLeft(flip,leftSpace,rightSpace,H);
        }
        if(id is SpellId.WanJian or SpellId.ZiXiao or SpellId.LiuHuo){
            double need=def.BoundsH[2]*H;
            double leftSpace=x+W/2-work.Left,rightSpace=work.Right-(x+W/2);
            double curSpace=flip?leftSpace:rightSpace,altSpace=flip?rightSpace:leftSpace;
            if(curSpace<need&&altSpace>curSpace)flip=!flip;
        }
        spellReturnPose=pose is Pose.Meditation or Pose.Sit or Pose.Idle?pose:Pose.Idle;
        Detach();swordTrip=settling=false;duration=0;replayRealm=0;
        activeSpell=id;spellStart=now;
        spellClock.Start(now);
        spellNextFrameMs=now;
        spellSoundWave=id is SpellId.WanJian or SpellId.LiuHuo?1:0;
        spellCooldowns.Begin(id,now,sp.Defaults.GlobalCooldownMs);
        pose=id==SpellId.WanJian?Pose.SummonSword:Pose.CastHandSeal;
        next=now+def.DurationMs;
        (fairy as CharacterRenderer)?.SetCast(id,sp,def,0);
        fxDue=0;
        if(p.Quiet)UpdateWallpaperPlaybackAndSync(now,immersive);
        if(!Testing&&!p.Quiet){
            switch(id){
                case SpellId.WanJian:
                    AudioManager.Shared.Play("ten_thousand_swords");
                    break;
                case SpellId.LiuHuo:
                    AudioManager.Shared.Play("fireball");
                    break;
                case SpellId.ZiXiao:
                    break;
                default:
                    if(AudioSceneMapper.ResolveSpellAudioEvent(id.ToString()) is string sound)
                        AudioManager.Shared.Play(sound);
                    break;
            }
        }
        if(timer.IsEnabled)timer.Interval=TimeSpan.FromMilliseconds(1);
        return true;
    }
    void PlaySpellWaveSound(SpellId id,long elapsedMs){
        if(id is not (SpellId.WanJian or SpellId.LiuHuo or SpellId.ZiXiao))return;
        while(spellSoundWave<SpellKeyframeTiming.AttackWaveCount){
            int wave=spellSoundWave;
            long cue=id==SpellId.WanJian?SpellKeyframeTiming.SwordWaveMs(wave):
                id==SpellId.LiuHuo?(long)SpellKeyframeTiming.FireLaunchMs(wave,0)-840:
                SpellKeyframeTiming.ThunderStrikeMs(wave)-660;
            if(elapsedMs<cue)return;
            spellSoundWave++;
            if(!Testing&&!p.Quiet)
                AudioManager.Shared.Play(id==SpellId.WanJian?"sword_qi":id==SpellId.LiuHuo?"fireball":"heavenly_thunder");
        }
    }

    internal void CancelSpell(bool restorePose=true){
        if(activeSpell==null)return;
        activeSpell=null;
        (fairy as CharacterRenderer)?.SetSpellPose(null);
        (fairy as CharacterRenderer)?.SetPinnedFrame(null);
        StopEffects();
        if(restorePose&&pose is not (Pose.Breakthrough or Pose.Celebration or Pose.Dragged)){
            pose=spellReturnPose;
            next=Environment.TickCount64+3000;
        }
        if(p.Quiet)UpdateWallpaperPlaybackAndSync(Environment.TickCount64,immersive);
    }
    readonly Routine routine=new();
    int replayRealm;
    bool replayingRealm=>replayRealm>0;
    Pose? reward;
    long activeSince;
    bool notifyError;
#if NET10_0_OR_GREATER
    System.Drawing.Rectangle GetWallpaperBounds()=>
        (handle!=0?Forms.Screen.FromHandle(handle):Forms.Screen.FromPoint(new((int)Math.Round(x+W/2),(int)Math.Round(y+H/2)))).Bounds;
    bool ChooseInScene(SceneDefinition scene,Intent intent){
        var wb=GetWallpaperBounds();
        var (curNx,curNy)=SceneNavigationEngine.ToNormalizedCoordinates(x,y,wb.Left,wb.Top,wb.Width,wb.Height,W,H);
        SceneSpotKind? desiredKind=intent switch{
            Intent.Meditate=>SceneSpotKind.Meditate,
            Intent.Sleep=>SceneSpotKind.Sleep,
            Intent.Study=>SceneSpotKind.Read,
            Intent.Rest=>rng.Next(2)==0?SceneSpotKind.Stand:SceneSpotKind.Sit,
            Intent.Cast=>SceneSpotKind.SpellCast,
            _=>null
        };
        if(intent is Intent.Visit or Intent.Perch or Intent.Cursor){
            int pick=rng.Next(20);
            desiredKind=pick switch{
                0 or 1 or 2 or 3=>SceneSpotKind.Meditate,
                4 or 5 or 6 or 7=>SceneSpotKind.Sit,
                8 or 9 or 10 or 11=>SceneSpotKind.Stand,
                12 or 13 or 14 or 15=>SceneSpotKind.Read,
                19=>SceneSpotKind.Sleep,
                _=>null
            };
        }

        double targetNx,targetNy;
        bool forceFlight=intent==Intent.Glide;
        SceneSpot? spot=null;

        if(forceFlight && sceneNav.FindRandomFlightPoint(scene,rng) is NormalizedPoint fp){
            targetNx=fp.X;targetNy=fp.Y;
        }else if(desiredKind is SceneSpotKind zKind && sceneNav.FindRandomPointInActivityZone(scene,zKind,rng) is NormalizedPoint zp){
            targetNx=zp.X;targetNy=zp.Y;
        }else if(desiredKind is SceneSpotKind sKind && (sceneNav.FindRandomSpot(scene,sKind,rng) is SceneSpot foundSpot)){
            spot=foundSpot;targetNx=foundSpot.X;targetNy=foundSpot.Y;
        }else if(forceFlight && (sceneNav.FindRandomSpot(scene,SceneSpotKind.SwordMount,rng) is SceneSpot fSpot)){
            spot=fSpot;targetNx=fSpot.X;targetNy=fSpot.Y;
        }else if(sceneNav.FindRandomWalkablePoint(scene,rng) is NormalizedPoint wp){
            targetNx=wp.X;targetNy=wp.Y;
            desiredKind=null;
        }else{
            var anySpot=sceneNav.FindRandomSpot(scene,null,rng);
            if(anySpot==null)return false;
            spot=anySpot;targetNx=anySpot.X;targetNy=anySpot.Y;
            desiredKind=anySpot.Kind;
        }

        var plan=sceneNav.PlanMove(scene,curNx,curNy,targetNx,targetNy,allowFlight:true,spot:spot);
        var (destX,destY)=SceneNavigationEngine.ToScreenCoordinates(plan.TargetNormalizedX,plan.TargetNormalizedY,wb.Left,wb.Top,wb.Width,wb.Height,W,H);
        double dist=Math.Sqrt(Math.Pow(destX-x,2)+Math.Pow(destY-y,2));

        Pose endPose=intent==Intent.Cast?Pose.Magic:desiredKind switch{
            SceneSpotKind.Meditate=>Pose.Meditation,
            SceneSpotKind.Sleep=>Pose.Sleep,
            SceneSpotKind.Read=>Pose.ReadBook,
            SceneSpotKind.Sit=>Pose.Sit,
            SceneSpotKind.Stand=>Pose.Idle,
            _=>forceFlight?Pose.Fly:Pose.Idle
        };

        if(dist<H*0.2){
            if(spot!=null)flip=spot.PreferFlipLeft;
            if(intent==Intent.Cast)CastAutoSpell(5);
            else Select(endPose,endPose==Pose.Meditation?12:endPose==Pose.Sleep?8:5);
            return true;
        }
        arrivalFlip=spot?.PreferFlipLeft;
        Pose movePose=(forceFlight||plan.RequiresFlight)
            ?Pose.Fly
            :(dist>0.8*H?Pose.Run:(dist>0.3*H&&rng.Next(5)==0?Pose.Jump:Pose.Walk));
        Move(movePose,destX,destY,endPose);
        return true;
    }
#endif
    void Choose(){
#if NET10_0_OR_GREATER
        if(HasOpenCompanionPanel()&&!Testing){
            Select(focusActive?Pose.Meditation:Pose.WriteNotes,6);
            return;
        }
#endif
        long now=Environment.TickCount64;
        var mouse=Forms.Cursor.Position;
        bool near=Math.Abs(mouse.X-x-W/2)<W && Math.Abs(mouse.Y-y-H/2)<H*.7;
        var intent=routine.Decide(now,p.Quiet,Native.Inactive(),activeSince>0&&now-activeSince>=20000,near,rng.Next(12));
#if NET10_0_OR_GREATER
        if(IsSceneNavigationActive && activeScene!=null && intent is not (Intent.Greet or Intent.Assist)){
            if(ChooseInScene(activeScene,intent))return;
        }
#endif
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
            case Intent.Cast:CastAutoSpell();break;
            default:
                if(Math.Abs(y-b)>20)FallFromEdge();
                else Move(Math.Abs(a-x)>.8*H?Pose.Run:Pose.Walk,a,b,Pose.Landing);
                break;
        }
    }
    void CastAutoSpell(double fallbackSeconds=CastSeconds){
#if NET10_0_OR_GREATER
        if(!Testing && !p.Quiet && p.Effects.Enabled &&
           SpellPack.Shared is SpellPack sp && sp.Defaults.AllowAutoCast &&
           activeSpell==null && activeCombo==null){
            long now=Environment.TickCount64;
            var candidates=new List<SpellId?>{null};
            if(CanCastSpell(SpellId.WanJian,now)){
                candidates.Add(SpellId.WanJian);
                candidates.Add(SpellId.WanJian);
                candidates.Add(SpellId.WanJian);
            }
            foreach(var id in Enum.GetValues<SpellId>().Where(id=>id!=SpellId.WanJian)){
                if(CanCastSpell(id,now))
                    candidates.Add(id);
            }
            if(candidates.Count>1 && candidates[rng.Next(candidates.Count)] is SpellId chosen && CastSpell(chosen))
                return;
        }
#endif
        Select(Pose.Magic,fallbackSeconds);
    }
    void AfterPose(long now,bool inactive){
        if(p.Quiet||inactive){Choose();return;}
        if(perch!=0&&!walkingEdge){
            if(browserGreetPending){
                browserGreetPending=false;
                pose=CompanionPoseFor(perchKind,focusActive,rng.Next(6));
                next=now+6000;
                return;
            }
            if(p.WindowInteraction.Level==InteractionLevel.Quiet||focusActive){
                pose=CompanionPoseFor(perchKind,focusActive,rng.Next(6));
                next=now+8000;
                return;
            }
            Patrol();
            return;
        }
        switch(pose){
            case Pose.Thinking:
#if NET10_0_OR_GREATER
                if(IsSceneNavigationActive && activeScene!=null)ChooseInScene(activeScene,Intent.Roam);
                else Explore();
#else
                Explore();
#endif
                break;
            case Pose.Angry:Select(Pose.Sad,1.6);break;
            case Pose.Working:
                if(!IsSceneNavigationActive)CastAutoSpell();
                else Select(Pose.Magic,CastSeconds);
                break;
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
        if(activeSpell!=null&&now+1<spellNextFrameMs)return;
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
            var fgHandle=Native.GetForegroundWindow();
            bool isExpanded=active.Contains(screen.Bounds)||Native.IsMaximized(fgHandle);
            full=!Testing&&p.WindowInteraction.AutoHideFullscreen&&isExpanded;
            immersive=isExpanded||(!active.IsEmpty&&Forms.Screen.AllScreens.Any(s=>active.Contains(s.Bounds)));
            if((hidden||full)==IsVisible){if(IsVisible)Hide();else Show();}
#if NET10_0_OR_GREATER
            UpdateWindowCompanion(now);
            SyncClickThrough();
            UpdateWallpaperPlaybackAndSync(now,Native.IsFullscreenAppActive(handle)||isExpanded);
#endif
            string old=reason;
            reason=PreviewActive()?"Xem trước":hidden?"Đã ẩn":full?"Toàn màn hình":locked?"Khóa máy":dark?"Tắt màn hình":asleep?"Ngủ":
                !IsVisible||!Native.Bounds(handle).IntersectsWith(screen.Bounds)?"Ngoài màn hình":
                Native.Covered(handle,Native.Bounds(handle))?"Bị che":"Đang tích lũy";
            var before=Stage.At(p.Total);
            bool up=p.Tick(now,!replayingRealm&&reason=="Đang tích lũy",DateTime.Now);
            if(up||before.Level!=Stage.At(p.Total).Level){
                if(up||reward==null)reward=up?Pose.Breakthrough:Pose.Celebration;
#if NET10_0_OR_GREATER
                if(up){
                    var stNow=Stage.At(p.Total);
                    sceneEventBus.Publish(new BreakthroughEvent(stNow.Index,Stage.All[stNow.Index].Name,now));
                }
#endif
                if(!up&&!p.Quiet&&!Testing)tray.ShowBalloonTip(4000,"Tiểu Thanh Y",Stage.At(p.Total).ToString(),Forms.ToolTipIcon.Info);
                Save();
            }
            if(old!=reason||now>=save)Save();
            if(!drag && perch==0 && work!=screen.WorkingArea){
#if NET10_0_OR_GREATER
                if(IsSceneNavigationActive){
                    work=screen.WorkingArea;
                    var wb=screen.Bounds;
                    (x,y)=SceneNavigationEngine.ToScreenCoordinates(sceneNormX,sceneNormY,wb.Left,wb.Top,wb.Width,wb.Height,W,H);
                }
#endif
                Place();
            }
            if(now>=scan&&!reading&&reason=="Đang tích lũy"&&!paused&&!p.Quiet){scan=now+(target==null?16000:2000);ReadIcons();}
            UpdateRealmMenu();
            RefreshProfile();
#if NET10_0_OR_GREATER
            CheckAlarms(now);
#endif
        }
        long stampNow=System.Diagnostics.Stopwatch.GetTimestamp();
        double dt=motionStamp==0?0.016:Math.Clamp((stampNow-motionStamp)/(double)System.Diagnostics.Stopwatch.Frequency,0.001,0.1);
        motionStamp=stampNow;
        frame=now;
        bool rest=!IsVisible||dark||locked||asleep;
        if(rest!=wasRestingForAudio){
            wasRestingForAudio=rest;
            if(rest)AudioManager.Shared.SetAmbience(null,0.5);
            else SyncAmbience(force:true);
        }
        if(reason!="Đang tích lũy" && pose is (Pose.Breakthrough or Pose.Celebration)){
            if(!replayingRealm)reward=pose;
            Select(Pose.Idle,2);
        }
        if(rest){
            SyncVsyncLoop(false);
            if(bellPatrolling)StopBellPatrol(false);
            if(activeCombo!=null)StopCombo(false);
            timer.Interval=TimeSpan.FromMilliseconds(500);return;
        }
        if(activeSpell==null&&!drag&&reason=="Đang tích lũy"&&reward.HasValue){
            var levelPose=reward.Value;reward=null;Select(levelPose,levelPose==Pose.Breakthrough?BreakthroughSeconds:3);
        }else if(notifyError&&!p.Quiet&&!drag&&!paused&&pose is Pose.Idle or Pose.Thinking){
            notifyError=false;Select(Pose.Error,2);
        }
        if(pose==Pose.Breakthrough&&now>=next){
            if(!replayingRealm&&!p.Quiet&&!Testing)tray.ShowBalloonTip(4000,"Đột phá thành công",Stage.At(p.Total).ToString(),Forms.ToolTipIcon.Info);
            Select(Pose.Happy,2.4);
        }
        if(paused&&pose==Pose.Magic&&now>=next)Select(Pose.Happy,2);
#if NET10_0_OR_GREATER
        if(customPoseUntil>0&&now>=customPoseUntil)ClearCustomPose();
        if(bubble?.IsVisible==true){
            if(now>=bubbleUntil||hidden||full||p.Quiet)bubble.Hide();
            else bubble.ShowMessage(bubbleText,new Rect(x,y,W,H),!flip,BubbleHeadTopRatio(),new Rect(work.Left,work.Top,work.Width,work.Height),Topmost,handle);
        }
#endif
        if(activeSpell is SpellId runningSpell){
            if(!p.Effects.Enabled||hidden||full||drag||locked||asleep||dark||SpellPack.Shared is not SpellPack sp||
               !sp.Spells.TryGetValue(runningSpell.ToString(),out var def)){
                CancelSpell(!drag);
            }
        }
#if NET10_0_OR_GREATER
        if(bellPatrolling&&!drag&&!paused&&activeSpell==null){
            if(pose!=Pose.RunBell||now>=next){
                StopBellPatrol(true);
            }else{
                double speedPx=H*1.05;
                x+=(flip?-1:1)*speedPx*dt;
                if(x<=bellMinX){x=bellMinX;flip=false;}
                else if(x>=bellMaxX){x=bellMaxX;flip=true;}
                Place();
                if(!p.Quiet&&now>=nextBellSound){
                    AudioManager.Shared.PlayNotification();
                    nextBellSound=now+1150;
                }
            }
        }
        if(activeCombo!=null&&!drag&&!paused&&!bellPatrolling){
            if(now>=comboStepEnd)AdvanceCombo(now);
        }
#endif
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
                    if(!settling&&arrivalFlip is bool af){flip=af;arrivalFlip=null;}
                    next=now+(settling?(swordTrip?480:arrival==Pose.Sit?140:240):arrival==Pose.Landing?560:arrival==Pose.WaveHello?1600:5000);
                    swordTrip=false;duration=0;
#if NET10_0_OR_GREATER
                    fxDue=0;
#endif
                }
            }else if(now>=next){
                if(pose==Pose.Landing&&settling){
                    settling=false;pose=arrival;
                    if(arrivalFlip is bool af){flip=af;arrivalFlip=null;}
                    next=now+5000;
                }else AfterPose(now,Native.Inactive());
            }
        }
        long renderTime=Environment.TickCount64;
        if(activeSpell is SpellId castId && SpellPack.Shared is SpellPack castPack &&
           castPack.Spells.TryGetValue(castId.ToString(),out var castDef)){
            long castElapsed=spellClock.Advance(renderTime,castDef.DurationMs);
            if(castElapsed>=castDef.DurationMs)CancelSpell(true);
            else{
                PlaySpellWaveSound(castId,castElapsed);
                (fairy as CharacterRenderer)?.SetCast(castId,castPack,castDef,castElapsed);
            }
        }
        double delay=fairy.DrawLive(pose,renderTime/1000d,flip,p.Quiet);
#if NET10_0_OR_GREATER
        delay=Math.Min(delay,Effects(renderTime));
        if(activeSpell!=null)delay=Math.Min(delay,p.Effects.ReduceMotion||p.Effects.AutoReduce&&immersive?1000d/30:1000d/60);
#endif
        if((duration>0&&!paused)||settling||pose==Pose.Landing||drag||bellPatrolling)delay=Math.Min(delay,(swordTrip||settling||bellPatrolling||pose is Pose.Landing or Pose.Walk or Pose.Run or Pose.RunBell)&&!p.Quiet&&!p.Effects.ReduceMotion?15:30);
        if(perch!=0)delay=Math.Min(delay,80);
        if(!paused&&!drag&&duration==0)delay=Math.Min(delay,next-renderTime);
        delay=Math.Min(delay,check-renderTime);
        double minFrameMs=perfManager.ResolveMinFrameDelayMs(duration>0&&!paused,activeSpell!=null,rest);
        // Baked spell layers can use 30 fps even on software rendering when
        // the selected performance budget and user cap permit it.
        if(activeSpell!=null&&perfManager.PreferredFpsCap==24&&p.Wallpaper.FpsCap>=30&&minFrameMs<=1000d/24+.01)
            minFrameMs=1000d/30;
        delay=Math.Max(delay,minFrameMs);
        if(activeSpell!=null){
            // Preserve fractional frame deadlines instead of rounding every
            // update to the next system timer tick. Drop debt after a stall.
            spellNextFrameMs+=delay;
            if(spellNextFrameMs<=renderTime)spellNextFrameMs=renderTime+delay;
        }
        bool highFreq=!Testing&&!paused&&!rest&&(swordTrip||pose is Pose.Fly or Pose.Landing||activeSpell!=null);
        SyncVsyncLoop(highFreq);
        timer.Interval=TimeSpan.FromMilliseconds(activeSpell!=null?
            Math.Max(1,spellNextFrameMs-Environment.TickCount64):
            highFreq?33:Math.Max(1,delay-(Environment.TickCount64-renderTime)));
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
