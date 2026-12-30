#if NET10_0_OR_GREATER
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TienLinh;

// Preserve transparency at soft edges while strengthening the colored midtones.
internal static class SpellClarity
{
    static readonly byte[] alphaTable=Enumerable.Range(0,256).Select(value=>{
        double a=value/255d;
        double mid=Math.Clamp((a-.045)/.35,0,1);
        mid=mid*mid*(3-2*mid);
        return (byte)Math.Clamp(Math.Round(255*(a+a*(1-a)*(.30+.61*mid))),0,255);
    }).ToArray();

    internal static bool IsMagicPose(Pose pose) => pose is Pose.Magic or Pose.CastHandSeal
        or Pose.SummonSword or Pose.Breakthrough or Pose.Meditation;

    internal static double ActionBrightness(Pose pose,double brightness,double qualityAlpha,bool reduced,double progress)
    {
        double light=Math.Clamp(brightness,0,1);
        // Low quality and reduced motion limit frame rate and particles, not the
        // brightness of the remaining spell artwork.
        if(!IsMagicPose(pose))light*=qualityAlpha*(reduced?.65:1);
        if(pose==Pose.Meditation)light*=.62+.38*Math.Clamp(progress,0,1);
        return light;
    }

    internal static double Opacity(double value)
    {
        double a=Math.Clamp(value,0,1);
        return a+.48*a*(1-a);
    }

    internal static BitmapSource Grade(BitmapSource source)
    {
        int width=source.PixelWidth,height=source.PixelHeight,stride=width*4;
        var pixels=new byte[stride*height];
        var converted=new FormatConvertedBitmap(source,PixelFormats.Bgra32,null,0);
        converted.CopyPixels(pixels,stride,0);
        for(int i=0;i<pixels.Length;i+=4){
            if(pixels[i+3]==0)continue;
            int b=pixels[i],g=pixels[i+1],r=pixels[i+2];
            int luma=(r*54+g*183+b*19)/256;
            pixels[i]=Tone(b,luma);
            pixels[i+1]=Tone(g,luma);
            pixels[i+2]=Tone(r,luma);
            pixels[i+3]=alphaTable[pixels[i+3]];
        }
        var graded=BitmapSource.Create(width,height,96,96,PixelFormats.Bgra32,null,pixels,stride);
        graded.Freeze();
        return graded;
    }

    static byte Tone(int channel,int luma)
    {
        int saturated=Math.Clamp(luma+(channel-luma)*112/100,0,255);
        return (byte)Math.Clamp(saturated+saturated*(255-saturated)/1950,0,255);
    }
}
#endif
