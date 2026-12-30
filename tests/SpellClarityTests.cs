using System.Windows.Media;
using System.Windows.Media.Imaging;
using TienLinh;
using Xunit;

public sealed class SpellClarityTests
{
    [Fact]
    public void OpacityPreservesTheLimitsAndRaisesMidtones()
    {
        Assert.Equal(0d,SpellClarity.Opacity(0));
        Assert.Equal(1d,SpellClarity.Opacity(1));
        double previous=0;
        for(int i=1;i<100;i++){
            double original=i/100d;
            double enhanced=SpellClarity.Opacity(original);
            Assert.True(enhanced>original);
            Assert.True(enhanced>previous);
            Assert.InRange(enhanced,0,1);
            previous=enhanced;
        }
    }

    [Fact]
    public void GradeKeepsTransparentEdgesAndStrengthensPartiallyOpaqueArt()
    {
        byte[] pixels={
            0,0,0,0,
            60,120,200,100,
            60,120,200,255
        };
        var original=BitmapSource.Create(3,1,96,96,PixelFormats.Bgra32,null,pixels,12);
        var result=SpellClarity.Grade(original);
        var actual=new byte[pixels.Length];
        result.CopyPixels(actual,12,0);
        Assert.Equal(0,actual[3]);
        Assert.InRange(actual[7],101,254);
        Assert.Equal(255,actual[11]);
        Assert.True(actual[6]-actual[4]>pixels[6]-pixels[4]);
        Assert.True(result.IsFrozen);
        Assert.Equal(original.PixelWidth,result.PixelWidth);
        Assert.Equal(original.PixelHeight,result.PixelHeight);
    }
}
