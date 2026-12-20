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
        Effects();
    }
    public void Equip(Progress p)
    {
        blade=p.Sword;Embroidery.Visibility=p.Dress==0?Visibility.Hidden:Visibility.Visible;
        foreach(var pair in new[]{("Silk",p.Dress),("Blade",p.Sword)})
            Resources[pair.Item1]=new SolidColorBrush((Color)ColorConverter.ConvertFromString(Design.colors[pair.Item2]));
    }
}
