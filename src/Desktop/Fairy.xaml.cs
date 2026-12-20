using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Text.Json;

namespace TienLinh;
public enum Pose { Idle,Blink,Walk,Run,Jump,Fall,Landing,Fly,Sit,Climb,Meditation,Sleep,Magic,Happy,Angry,Sad,Thinking,Talking,Dragged,Working,Celebration,Error,Breakthrough }
public class Design {public string name {get;set;}=""; public string[] colors {get;set;}=[]; public string[] costumes {get;set;}=[]; public string[] artifacts {get;set;}=[];}
public partial class Fairy : UserControl
{
    public readonly Design Design=JsonSerializer.Deserialize<Design>(typeof(Fairy).Assembly.GetManifestResourceStream("manifest.json")!)!;
    public Fairy()
    {
        InitializeComponent();
        for(int i=0;i<18;i++)Dust.Children.Add(new Ellipse{Width=4,Height=4,Fill=i%2==0?Brushes.Plum:Brushes.Gold});
    }
    public void Equip(Progress p)
    {
        foreach(var pair in new[]{("Silk",p.Dress),("Blade",p.Sword)})
            Resources[pair.Item1]=new SolidColorBrush((Color)ColorConverter.ConvertFromString(Design.colors[pair.Item2]));
    }
    public void Draw(Pose pose,double t,bool flip,bool quiet)
    {
        var calm=pose is Pose.Sleep or Pose.Meditation;
        var sit=calm||pose==Pose.Sit;
        var cast=pose is Pose.Breakthrough or Pose.Celebration or Pose.Magic;
        double breath=Math.Sin(2*t), swing=Math.Sin(t*(pose==Pose.Run?17:10));
        double step=pose is Pose.Walk or Pose.Run or Pose.Climb? swing*24 : pose==Pose.Sit ? 13*Math.Sin(t*4):0;
        bool closed=calm||pose==Pose.Blink||t%4.1<.16;
        Scene.RenderTransform=new ScaleTransform(flip?-1:1,1,90,100);
        Closed.Visibility=closed?Visibility.Visible:Visibility.Hidden;
        Eyes.Visibility=closed?Visibility.Hidden:Visibility.Visible;
        Sword.Visibility=pose==Pose.Fly||cast?Visibility.Visible:Visibility.Hidden;
        Cloud.Visibility=calm?Visibility.Visible:Visibility.Hidden;
        Body.RenderTransform=new TranslateTransform(0,breath*2-Math.Abs(step)/6+(sit?5:0)-(pose==Pose.Fly?6:0));
        Head.RenderTransform=new RotateTransform(pose switch{Pose.Sleep=>15,Pose.Thinking=>-12,Pose.Dragged=>swing*9,Pose.Sad or Pose.Error=>10,_=>breath*3},90,99);
        Mouth.RenderTransform=new ScaleTransform(1,pose switch{Pose.Happy or Pose.Celebration=>2,Pose.Sad or Pose.Angry or Pose.Error=>-1,Pose.Talking=>1+swing,_=>1},90,95);
        Locks.RenderTransform=new RotateTransform(4*breath+(pose==Pose.Fly?12:0),90,60);
        Ribbon.RenderTransform=new RotateTransform(8*Math.Sin(t*3),90,130);
        LeftFoot.RenderTransform=new RotateTransform(step+(sit?60:0),78,158);
        RightFoot.RenderTransform=new RotateTransform(-step-(sit?60:0),102,158);
        double arms=cast||pose is Pose.Jump or Pose.Dragged?75:calm?-45:step*.6+breath*6;
        Sleeve.RenderTransform=new RotateTransform(arms,68,111);
        Wave.RenderTransform=new RotateTransform(pose==Pose.Happy?-82+20*swing:step==0?-arms:arms,112,111);
        Dust.Visibility=quiet?Visibility.Hidden:Visibility.Visible;
        if(quiet)return;
        for(int i=0;i<Dust.Children.Count;i++){
            var d= Dust.Children[i];
            var f=(t*(cast?.9:.26)+i*.618)%1;
            d.Opacity=Math.Sin(f*Math.PI)*(cast?1:.65);
            Canvas.SetLeft(d,90+(cast?82:71)*Math.Cos(i*7+t));
            Canvas.SetTop(d,190-f*(cast?180:85));
        }
    }
}


