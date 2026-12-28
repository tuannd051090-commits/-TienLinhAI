#if NET10_0_OR_GREATER
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace TienLinh;

internal sealed class Regalia
{
    readonly Dictionary<BitmapSource,BitmapSource> cache=new();
    int selected;
    Color tint;
    public readonly System.Windows.Shapes.Path Charm=new(){
        IsHitTestVisible=false, StrokeThickness=5, StrokeLineJoin=PenLineJoin.Round,
        Stroke=Brushes.LemonChiffon,Visibility=Visibility.Collapsed,
        Effect=new System.Windows.Media.Effects.DropShadowEffect{ShadowDepth=0,BlurRadius=16,Color=Colors.DarkSlateBlue}
    };
    public void Equip(int dress,int artifact,string[] colors){
        if(selected!=dress){
            cache.Clear();
            selected=dress;
            tint=(Color)ColorConverter.ConvertFromString(colors[dress]);
        }
        string? shape=artifact switch{
            4=>"M80,10 A60,60 0 1 0 130,100 A53,53 0 0 1 80,10 Z M104,24 L111,47 134,54 111,61 104,84 97,61 74,54 97,47 Z",
            5=>"M70,118 L5,48 Q70,-12 135,48 Z M70,118 L36,28 M70,118 L70,19 M70,118 L104,28 M70,118 L70,145",
            6=>"M70,117 Q-7,109 5,53 Q41,54 70,117 Z M70,117 Q147,109 135,53 Q99,54 70,117 Z M70,116 Q19,66 70,6 Q121,66 70,116 Z M70,78 L70,116",
            7=>"M70,6 L105,57 70,131 35,57 Z M35,57 L105,57 M70,6 L56,57 70,131 84,57 Z M23,30 Q-13,88 70,141 Q153,88 117,30",
            _=>null
        };
        Charm.Visibility=shape==null?Visibility.Collapsed:Visibility.Visible;
        if(shape==null)return;
        Charm.Data=Geometry.Parse(shape);
        var c=(Color)ColorConverter.ConvertFromString(colors[artifact]);
        Charm.Fill=new LinearGradientBrush(Colors.White,c,70);
        ((System.Windows.Media.Effects.DropShadowEffect)Charm.Effect).Color=c;
    }
    public BitmapSource Apply(BitmapSource source){
        if(selected<4)return source;
        if(cache.TryGetValue(source,out var result))return result;
        var src=new FormatConvertedBitmap(source,PixelFormats.Bgra32,null,0);
        int stride=src.PixelWidth*4;
        var data=new byte[stride*src.PixelHeight];
        src.CopyPixels(data,stride,0);
        // Preserve warm embroidery and shadows. Map cool lavender highlights to silk.
        for(int i=0;i<data.Length;i+=4){
            int b=data[i],g=data[i+1],r=data[i+2];
            int chroma=Math.Min(b-g,b-r+10);
            if(data[i+3]==0||chroma<=3||b<100)continue;
            int strength=Math.Min(255,(chroma-3)*3);
            data[i]=(byte)(b-(255-tint.B)*strength/255*b/255);
            data[i+1]=(byte)(b-(255-tint.G)*strength/255*b/255);
            data[i+2]=(byte)(b-(255-tint.R)*strength/255*b/255);
        }
        result=BitmapSource.Create(src.PixelWidth,src.PixelHeight,96,96,PixelFormats.Bgra32,null,data,stride);
        result.Freeze();
        if(cache.Count>=32)cache.Clear();
        return cache[source]=result;
    }
}
#endif
