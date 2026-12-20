using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Text.Json;

namespace TienLinh;

public class Design {public string name {get;set;}=""; public string[] colors {get;set;}=[]; public string[] costumes {get;set;}=[]; public string[] artifacts {get;set;}=[];}
public partial class Fairy : UserControl
{
    public readonly Design Design=JsonSerializer.Deserialize<Design>(typeof(Fairy).Assembly.GetManifestResourceStream("manifest.json")!)!;
    public Fairy()
    {
        InitializeComponent();
        Effects();
    }
    public void Equip(int dress,int sword)
    {
        blade=sword;Embroidery.Visibility=dress==0?Visibility.Hidden:Visibility.Visible;
        foreach(var pair in new[]{("Silk",dress),("Blade",sword)})
            Resources[pair.Item1]=new SolidColorBrush((Color)ColorConverter.ConvertFromString(Design.colors[pair.Item2]));
    }
}

