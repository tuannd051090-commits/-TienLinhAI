using System.IO;
using Xunit;

namespace TienLinh.Tests;

public sealed class PerformanceAndAssetTests
{
    [Fact]
    public void PerformanceManager_ResolvesBudgetsAndFpsCaps()
    {
        var mgr = new PerformanceManager { Profile = PerformanceProfile.PowerSaver, PreferredFpsCap = 60 };
        var saver = mgr.ResolveBudget();
        Assert.Equal(15, saver.FpsCap);
        Assert.True(saver.ReduceMotion);

        mgr.Profile = PerformanceProfile.Showcase;
        var showcase = mgr.ResolveBudget();
        Assert.Equal(60, showcase.FpsCap);
        Assert.False(showcase.ReduceMotion);

        Assert.Equal(500, mgr.ResolveMinFrameDelayMs(false, false, true));
        Assert.True(mgr.ResolveMinFrameDelayMs(true, false, false) <= 1000d / 60 + 0.1);
        Assert.Equal(1000d/30,mgr.ResolveMinFrameDelayMs(false,true,false),6);
        mgr.Profile=PerformanceProfile.PowerSaver;
        Assert.Equal(1000d/15,mgr.ResolveMinFrameDelayMs(false,true,false),6);
    }

    [Fact]
    public void PerformanceManager_PreservesSoftwareRenderingCap(){
        var mgr=new PerformanceManager{Profile=PerformanceProfile.HighQuality,PreferredFpsCap=24};
        Assert.Equal(24,mgr.ResolveBudget().FpsCap);
        Assert.Equal(1000d/24,mgr.ResolveMinFrameDelayMs(false,true,false),6);
    }

    [Fact]
    public void PerformanceManager_DetectsHardwareProfiles()
    {
        Assert.Equal(PerformanceProfile.PowerSaver, PerformanceManager.DetectHardwareProfile(2, 4L * 1024 * 1024 * 1024));
        Assert.Equal(PerformanceProfile.Balanced, PerformanceManager.DetectHardwareProfile(6, 8L * 1024 * 1024 * 1024));
        Assert.Equal(PerformanceProfile.HighQuality, PerformanceManager.DetectHardwareProfile(12, 32L * 1024 * 1024 * 1024));
    }

    [Fact]
    public void SceneAssetManager_ValidatesAndReleases()
    {
        var assets = new SceneAssetManager();
        assets.MarkActive("thanh-van-tien-dao");
        Assert.Single(assets.ActiveSceneIds);

        string root = SceneManager.LocateScenesRoot();
        Assert.True(SceneAssetManager.ValidateAssetDirectory(Path.Combine(root, "thanh-van-tien-dao"), out var err), err);

        assets.ReleaseAll();
        Assert.Empty(assets.ActiveSceneIds);
    }
}
