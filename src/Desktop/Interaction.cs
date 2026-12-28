using Forms=System.Windows.Forms;
using RectI=System.Drawing.Rectangle;
namespace TienLinh;

internal record IconSpot(string Name,RectI Area);

public partial class Pet
{
    nint perch,foreground,candidateWindow;
    AppKind perchKind;
    IconSpot? target;
    double fraction;
    long followAt,candidateSince,nextCompanionAt,nextDialogueAt;
    bool walkingEdge,browserGreetPending;
    bool? arrivalFlip;

    void Detach(){
        perch=0;perchKind=AppKind.Unknown;target=null;walkingEdge=false;browserGreetPending=false;arrivalFlip=null;
    }

    internal static Pose CompanionPoseFor(AppKind kind,bool focusActive,int roll=0,bool isTopEdge=false){
        if(focusActive)return Pose.Meditation;
        return kind switch{
            AppKind.Document=>Pose.ReadBook,
            AppKind.Spreadsheet=>Pose.WriteNotes,
            AppKind.Presentation=>Pose.Thinking,
            AppKind.Browser=>roll%3==0?Pose.ReadBook:roll%3==1?Pose.Thinking:Pose.Meditation,
            AppKind.Explorer=>isTopEdge?Pose.PeekWindow:(roll%2==0?Pose.Thinking:Pose.Sit),
            _=>Pose.Sit
        };
    }

    void Explore(){
#if NET10_0_OR_GREATER
        if(IsSceneNavigationActive && activeScene!=null){
            ChooseInScene(activeScene,Intent.Roam);
            return;
        }
#endif
        Place();
        var options=icons.Where(i=>work.Contains(i.Area)&&i.Area.Top>=work.Top+H
            && i.Area!=target?.Area && i.Area.Left+i.Area.Width/2>=work.Left+W/2
            && i.Area.Left+i.Area.Width/2<=work.Right-W/2).OrderBy(i=>
                Math.Abs(i.Area.Left-x-W/2)+Math.Abs(i.Area.Top-y-H)).Take(6).ToArray();
        if(options.Length==0){
            Move(Pose.Fly,work.Left+rng.NextDouble()*(work.Width-W),work.Bottom-H,Pose.Idle);
            return;
        }
        var chosen=options[rng.Next(options.Length)];
        var b=chosen.Area;
        Move(Pose.Jump,b.Left+(b.Width-W)/2,b.Top-H*.87,Pose.Sit);
        target=chosen;
        scan=0;
    }

    void Edge(){
        if(!p.WindowInteraction.Enabled){Explore();return;}
        var window=foreground;
        if(!Attach(window))Explore();
    }

    bool Attach(nint window){
        if(!p.WindowInteraction.Enabled||window==0||window==handle)return false;
        var area=Native.Bounds(window);
        if(area.IsEmpty)return false;
        var winWork=Forms.Screen.FromRectangle(area).WorkingArea;
        var kind=WindowCompanion.ClassifyProcess(Native.ProcessName(window));
        bool maximized=Native.IsMaximized(window);
        double side=x+W/2<area.Left+area.Width/2?0:1;
        var spot=WindowCompanion.ComputeSafeSpot(area,winWork,W,H,kind,maximized,side);
        if(spot is not SafeSpot safe)return false;

        bool climb=safe.IsEdgePerch&&y>safe.Y+45&&Math.Abs(x-safe.X)<W;
        Pose endPose=kind==AppKind.Browser&&!focusActive?Pose.WaveHello:CompanionPoseFor(kind,focusActive,rng.Next(6),safe.IsTopEdge);
        Move(climb?Pose.Climb:Pose.Fly,safe.X,safe.Y,endPose);
        work=winWork;
        fraction=side;
        perch=window;
        perchKind=kind;
        browserGreetPending=kind==AppKind.Browser&&!focusActive;
        arrivalFlip=safe.LookLeft;
        return true;
    }

    void Patrol(){
        var area=Native.Bounds(perch);
        if(area.IsEmpty){FallFromEdge();return;}
        var winWork=Forms.Screen.FromRectangle(area).WorkingArea;
        bool maximized=Native.IsMaximized(perch);
        double nextFrac=1-fraction;
        var spot=WindowCompanion.ComputeSafeSpot(area,winWork,W,H,perchKind,maximized,nextFrac);
        if(spot is not SafeSpot safe||!safe.IsEdgePerch){
            var calmPose=CompanionPoseFor(perchKind,focusActive,rng.Next(6),spot?.IsTopEdge??false);
            Select(calmPose,6);
            return;
        }
        var window=perch;
        var kind=perchKind;
        fraction=nextFrac;
        Move(Pose.Walk,safe.X,safe.Y,CompanionPoseFor(kind,focusActive,rng.Next(6),safe.IsTopEdge));
        perch=window;
        perchKind=kind;
        walkingEdge=true;
    }

    void FallFromEdge(){
        Detach();
        var floorWork=Forms.Screen.FromPoint(new((int)(x+W/2),(int)(y+H/2))).WorkingArea;
        work=floorWork;
#if NET10_0_OR_GREATER
        if(IsSceneNavigationActive && activeScene!=null){
            var wb=GetWallpaperBounds();
            var (curNx,curNy)=SceneNavigationEngine.ToNormalizedCoordinates(x,y,wb.Left,wb.Top,wb.Width,wb.Height,W,H);
            var nearest=sceneNav.ClampToNearestWalkable(activeScene,curNx,curNy);
            var (destX,destY)=SceneNavigationEngine.ToScreenCoordinates(nearest.X,nearest.Y,wb.Left,wb.Top,wb.Width,wb.Height,W,H);
            Move(Math.Abs(destY-y)>1.2*H?Pose.Fly:Pose.Fall,destX,destY,Pose.Landing);
            return;
        }
#endif
        Move(Math.Abs(work.Bottom-H-y)>1.2*H?Pose.Fly:Pose.Fall,Math.Clamp(x,work.Left,Math.Max(work.Left,work.Right-W)),work.Bottom-H,Pose.Landing);
    }

    void Follow(long now){
        if(now<followAt)return;
        followAt=now+80;
        double left,top;
        if(perch!=0){
            if(!p.WindowInteraction.Enabled){FallFromEdge();return;}
            var area=Native.Bounds(perch);
            if(area.IsEmpty){FallFromEdge();return;}
            var winWork=Forms.Screen.FromRectangle(area).WorkingArea;
            var spot=WindowCompanion.ComputeSafeSpot(area,winWork,W,H,perchKind,Native.IsMaximized(perch),fraction);
            if(spot is not SafeSpot safe){FallFromEdge();return;}
            work=winWork;
            left=safe.X;
            top=safe.Y;
            if(duration==0&&pose==Pose.PeekWindow&&!safe.IsTopEdge){
                flip=safe.LookLeft;
                Select(CompanionPoseFor(perchKind,focusActive,0,isTopEdge:false),6);
            }
        }else if(target!=null){
            var spot=icons.Where(i=>i.Name==target.Name).OrderBy(i=>Math.Abs(i.Area.X-target.Area.X)+Math.Abs(i.Area.Y-target.Area.Y)).FirstOrDefault();
            if(spot==null||!work.Contains(spot.Area)||spot.Area.Top<work.Top+H){FallFromEdge();return;}
            target=spot;
            left=spot.Area.Left+(spot.Area.Width-W)/2;
            top=spot.Area.Top-H*.87;
        }else return;
        if(duration>0){
            if(walkingEdge){startX+=left-tx;originY+=top-ty;}
            tx=left;ty=top;
            if(Math.Abs(tx-x)>4)flip=tx<x;
        }else if(Math.Abs(x-left)>.5||Math.Abs(y-top)>.5){
            // Smoothly follow dragged or resized windows instead of snapping abruptly.
            x+=(left-x)*0.72;
            y+=(top-y)*0.72;
            if(Math.Abs(left-x)<1.2)x=left;
            if(Math.Abs(top-y)<1.2)y=top;
            Place();
        }
    }

    void UpdateWindowCompanion(long now){
        if(Testing||HasOpenCompanionPanel()||!p.WindowInteraction.Enabled||hidden||full||drag||paused||bellPatrolling||activeSpell!=null||activeCombo!=null){
            return;
        }
        var fg=Native.GetForegroundWindow();
        if(!Native.IsEligibleCompanionWindow(fg,handle))return;

        if(fg!=candidateWindow){
            candidateWindow=fg;
            candidateSince=now;
            return;
        }

        // Debounce rapid Alt+Tab / window switching (2.3s stability)
        if(now-candidateSince<WindowCompanion.StabilityDelayMs)return;

        if(perch!=fg&&now>=nextCompanionAt&&!focusActive&&!p.Quiet){
            nextCompanionAt=now+WindowCompanion.CooldownMs(p.WindowInteraction.Level);
            if(Attach(fg)){
                if(p.WindowInteraction.AutoDialogue&&now>=nextDialogueAt){
                    var line=WindowCompanion.PickDialogue(perchKind,rng.Next(3));
                    if(!string.IsNullOrEmpty(line)){
                        nextDialogueAt=now+WindowCompanion.DialogueCooldownMs;
                        ShowBubble(line,4.5);
                    }
                }
            }
        }else if(perch!=0&&p.WindowInteraction.AutoDialogue&&!p.Quiet&&!focusActive&&now>=nextDialogueAt){
            var line=WindowCompanion.PickDialogue(perchKind,rng.Next(3));
            if(!string.IsNullOrEmpty(line)){
                nextDialogueAt=now+WindowCompanion.DialogueCooldownMs;
                ShowBubble(line,4.5);
            }
        }
    }

    void CursorTrip(){
        var cursor=Forms.Cursor.Position;
        if(!work.Contains(cursor)){Select(Pose.Thinking,2);return;}
        var side=cursor.X<work.Left+work.Width/2?1:-1;
        var gap=Math.Abs(cursor.X-x-W/2)<W?1.5*W:.8*W;
        Move(Pose.Fly,cursor.X+side*gap-W/2,cursor.Y-H/2,Pose.Happy);
    }
}
