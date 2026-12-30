using TienLinh;
using Xunit;

public sealed class MagicBrightnessTests
{
    [Theory]
    [InlineData(Pose.Magic)]
    [InlineData(Pose.CastHandSeal)]
    [InlineData(Pose.SummonSword)]
    [InlineData(Pose.Breakthrough)]
    public void MagicRetainsUserBrightnessInQuietLowQuality(Pose pose)
    {
        Assert.Equal(1d,SpellClarity.ActionBrightness(pose,1,.66,true,1));
        Assert.Equal(.5,SpellClarity.ActionBrightness(pose,.5,.66,true,1));
        Assert.Equal(0d,SpellClarity.ActionBrightness(pose,0,.66,true,1));
    }

    [Fact]
    public void ReducedMotionStillReducesOrdinaryEffectsAndMeditationRetainsItsProgress()
    {
        Assert.Equal(.66*.65,SpellClarity.ActionBrightness(Pose.Idle,1,.66,true,1),9);
        Assert.Equal(.62,SpellClarity.ActionBrightness(Pose.Meditation,1,.66,true,0),9);
        Assert.Equal(1d,SpellClarity.ActionBrightness(Pose.Meditation,1,.66,true,1));
    }

    [Fact]
    public void NormalHandSealTexturesHaveVividVariants()
    {
        var pack=VfxPack.Load(Assets.Shared.Root);
        foreach(var layer in pack.Profiles[nameof(Pose.CastHandSeal)].Layers){
            Assert.True(pack.MagicImages.TryGetValue(layer.Texture,out var artwork));
            Assert.True(artwork.IsFrozen);
        }
    }
}
