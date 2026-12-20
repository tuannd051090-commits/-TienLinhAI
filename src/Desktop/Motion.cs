using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using ShapePath=System.Windows.Shapes.Path;

namespace TienLinh;

public partial class Fairy
{
    readonly Canvas circle=new();
    readonly Canvas lotus=new();
    readonly Canvas bolts=new();
    readonly Canvas streaks=new();
    double previousTime,phase,age;
    Pose? lastPose;
    int blade;
    static ShapePath Line(string data,Brush stroke,double thickness,Brush? fill=null)
        =>new(){Data=Geometry.Parse(data),Stroke=stroke,StrokeThickness=thickness,Fill=fill};
    void Effects()
    {
        Aura.Children.Add(circle);
        Aura.Children.Add(lotus);
        Aura.Children.Add(streaks);
        Dust.Children.Add(bolts);
        foreach(int radius in new[]{72,80}){
            var ring=new System.Windows.Shapes.Ellipse{Width=radius*2,Height=radius*2,Stroke=Brushes.Gold,StrokeThickness=1.4};
            Canvas.SetLeft(ring,90-radius);Canvas.SetTop(ring,101-radius);circle.Children.Add(ring);
        }
        for(int i=0;i<12;i++){
            var mark=Line("M86 27 L90 17 94 27 90 32Z M90 32 L125 45 150 68",Brushes.LemonChiffon,1,Brushes.Goldenrod);
            mark.RenderTransform=new RotateTransform(30*i,90,101);
            circle.Children.Add(mark);
        }
        for(int i=-4;i<=4;i++){
            var petal=Line("M90 197 Q65 175 90 139 Q115 175 90 197Z",Brushes.White,1.2,
                new LinearGradientBrush(Colors.LavenderBlush,Colors.MediumPurple,90));
            petal.RenderTransform=new RotateTransform(19*i,90,197);
            lotus.Children.Add(petal);
        }
        bolts.Children.Add(Line("M40 22 L15 64 30 57 9 111 44 46 28 53Z M160 56 L142 102 158 95 141 154 174 81 158 89Z",Brushes.MediumPurple,1,Brushes.LightCyan));
        for(int i=0;i<4;i++){
            var trail=Line("M2 188 Q35 181 105 190",Brushes.LightCyan,1.8);
            Canvas.SetTop(trail,i*4-7);streaks.Children.Add(trail);
        }
        var star=Geometry.Parse("M0 -4 L1 -1 3 0 1 1 0 4 -1 1 -3 0 -1 -1Z");
        var heart=Geometry.Parse("M0 4 C-10 -3 -3 -7 0 -3 C3 -7 10 -3 0 4");
        for(int i=0;i<16;i++){
            var sparkle=new ShapePath{Data=star,Tag=heart,Fill=i%2==0?Brushes.Plum:Brushes.Gold};
            Dust.Children.Add(sparkle);
        }
    }
    static void Rotate(UIElement e,double target,double cx,double cy,double blend){
        if(e.RenderTransform is not RotateTransform r || r.IsFrozen){
            r=new RotateTransform(target,cx,cy);e.RenderTransform=r;
        }
        r.Angle+=(target-r.Angle)*blend;
    }
    static void Show(UIElement e,bool visible)=>e.Visibility=visible?Visibility.Visible:Visibility.Hidden;
    public void Draw(Pose pose,double t,bool flip,bool quiet){
        double dt=Math.Clamp(t-previousTime,0,.12);
        previousTime=t;
        if(lastPose!=pose){age=0;lastPose=pose;}else age+=dt;
        double blend=1-Math.Exp(-17*dt);
        bool storm=pose==Pose.Breakthrough;
        bool charging=storm&&age<1.7;
        bool cast=pose is Pose.Celebration or Pose.Magic || storm&&!charging;
        bool calm=pose is Pose.Sleep or Pose.Meditation || charging;
        bool fly=pose==Pose.Fly;
        bool happy=pose is Pose.Happy or Pose.Celebration;
        bool sit=pose==Pose.Sit;
        bool moving=pose is Pose.Walk or Pose.Run or Pose.Climb;
        phase+=dt*(pose==Pose.Run?15:moving?9:4);
        double breath=Math.Sin(2*t),swing=Math.Sin(phase);
        double step=moving?swing*(pose==Pose.Run?29:19):sit?20*swing:0;
        bool closed=calm||pose==Pose.Blink||t%4.1<.15;
        Scene.RenderTransform=new ScaleTransform(flip?-1:1,1,90,100);
        Show(Closed,closed);Show(Eyes,!closed);
        Show(Cloud,pose==Pose.Sleep);Show(Sword,fly);
        Show(lotus,pose==Pose.Meditation||charging);
        Show(circle,cast&&!quiet);Show(bolts,storm&&!charging&&!quiet&&age<3.7);
        Show(streaks,fly&&!quiet);
        bolts.Opacity=.6+.4*Math.Sin(age*32);
        circle.RenderTransform=new RotateTransform(t*36,90,101);
        circle.Opacity=.78+.22*breath;
        lotus.RenderTransform=new ScaleTransform(1+.04*breath,1+.12*breath,90,197);
        streaks.RenderTransform=new TranslateTransform(-8+8*Math.Sin(14*t),0);
        streaks.Opacity=.55+.25*Math.Sin(9*t);
        Sword.RenderTransform=new TranslateTransform(0,1.7*breath);
        Cloud.RenderTransform=new TranslateTransform(2*Math.Sin(t),2*breath);
        double squash=pose==Pose.Landing?.105*Math.Sin(Math.PI*Math.Min(1,age/.42)):0;
        var body=new TransformGroup();
        body.Children.Add(new ScaleTransform(.955+squash*.4,.96-squash,90,184));
        body.Children.Add(new TranslateTransform(0,breath*1.6-Math.Abs(step)/8+(calm?7:0)-(fly?3:0)));
        Body.RenderTransform=body;
        Rotate(Head,pose switch{Pose.Sleep=>12,Pose.Thinking=>-12,Pose.Dragged=>swing*9,Pose.Sad or Pose.Error=>9,Pose.Run=>6,Pose.Fly=>4,_=>breath*3},90,99,blend);
        Mouth.RenderTransform=new ScaleTransform(1,happy?1.9:pose is Pose.Sad or Pose.Angry or Pose.Error?-1:pose==Pose.Talking?1+swing:calm?.4:1,90,96);
        Rotate(Locks,2*breath+(fly?4:0),90,60,blend);
        Rotate(Ribbon,5*Math.Sin(t*(fly?6:3)),90,130,blend);
        Rotate(Skirt,fly?6:step*.15,90,120,blend);
        double spread=calm?64:pose==Pose.Jump?35:pose==Pose.Fall?15:0;
        Rotate(LeftFoot,step+spread,78,158,blend);
        Rotate(RightFoot,-step-spread,102,158,blend);
        double lift=cast?46+9*breath:pose is Pose.Jump or Pose.Dragged?58:calm?-43:fly?26:pose==Pose.Fall?40:breath*5;
        if(pose==Pose.Climb)lift=52;
        Rotate(Sleeve,lift+step*.8,68,111,blend);
        Rotate(Wave,happy?-51+14*swing:-lift+step*.8,112,111,blend);
        Show(Dust,!quiet);
        if(quiet)return;
        for(int i=1;i<Dust.Children.Count;i++){
            var d=(ShapePath)Dust.Children[i];
            var fraction=(t*(cast?.92:.3)+i*.618)%1;
            if((d.Uid=="heart")!=happy){d.Uid=happy?"heart":"star";var old=d.Data;d.Data=(Geometry)d.Tag;d.Tag=old;}
            d.Fill=happy?Brushes.HotPink:fly?(Brush)Resources["Blade"]:i%2==0?Brushes.Plum:Brushes.Gold;
            d.Opacity=Math.Sin(fraction*Math.PI)*(cast?1:.76);
            var side=i%2==0?-1:1;
            double dx=90+side*(63+17*Math.Sin(i+t));
            double dy=190-fraction*155;
            if(charging){dx=90+(dx-90)*(1-fraction);dy=165-48*fraction;}
            if(fly){dx=100*(1-fraction);dy=187+(blade+1)*3*Math.Sin(i+t*3);}
            d.RenderTransform=new TranslateTransform(dx,dy);
        }
    }
}
