using TienLinh;
using Xunit;
public class SwordRangeTests
{
    [Theory]
    [InlineData(120)]
    [InlineData(200)]
    [InlineData(300)]
    public void ShortHopOnlyWithinReach(double height){
        Assert.False(Route.NeedsSword(1.2*height,height));
        Assert.True(Route.NeedsSword(1.2*height+1,height));
    }
}
