using Forms=System.Windows.Forms;
using RectI=System.Drawing.Rectangle;
namespace TienLinh;

internal record IconSpot(string Name,RectI Area);

public partial class Pet
{
    nint perch,foreground;
    IconSpot? target;
    double fraction;
    long followAt;
    bool walkingEdge;
    void Detach(){
        perch=0;target=null;walkingEdge=false;
    }
    void Explore(){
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
        var window=foreground;
        if(!Attach(window))Explore();
    }
    bool Attach(nint window){
        var area=Native.Bounds(window);
        if(!Route.CanLand(area,work,W,H))return false;
        double side=x+W/2<area.Left+area.Width/2?0:1;
        var left=Route.Left(area,work,W,side);
        var top=area.Top-H*.87;
        bool climb=y>top+45 && Math.Abs(x-left)<W;
        Move(climb?Pose.Climb:Pose.Fly,left,top,Pose.Sit);
        fraction=side;perch=window;
        return true;
    }
    void Patrol(){
        var area=Native.Bounds(perch);
        if(!Route.CanLand(area,work,W,H)){FallFromEdge();return;}
        var window=perch;
        fraction=1-fraction;
        Move(Pose.Walk,Route.Left(area,work,W,fraction),area.Top-H*.87,Pose.Sit);
        perch=window;walkingEdge=true;
    }
    void FallFromEdge()=>Move(Pose.Fall,x,work.Bottom-H,Pose.Landing);
    void Follow(long now){
        if(now<followAt)return;
        followAt=now+80;
        double left,top;
        if(perch!=0){
            var area=Native.Bounds(perch);
            if(!Route.CanLand(area,work,W,H)){FallFromEdge();return;}
            left=Route.Left(area,work,W,fraction);
            top=area.Top-H*.87;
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
        }else if(Math.Abs(x-left)>.5||Math.Abs(y-top)>.5){
            x=left;y=top;Place();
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

