using System.IO;
using Xunit;

namespace TienLinh.Tests;

public sealed class ExtendedScenesTests
{
    [Theory]
    [InlineData("thanh-van-tien-dao", 0)]
    [InlineData("lien-hoa-linh-tri", 1)]
    [InlineData("truc-lam-tinh-vien", 2)]
    [InlineData("nguyet-cung-tien-canh", 3)]
    [InlineData("thien-kiep-linh-son", 4)]
    public void AllFiveScenes_LoadAndValidateCleanly(string sceneId, int expectedUnlockRealm)
    {
        var mgr = new SceneManager();
        int count = mgr.Reload();
        Assert.True(count >= 5);

        var entry = mgr.Find(sceneId);
        Assert.NotNull(entry);
        Assert.Equal(expectedUnlockRealm, entry!.Definition.UnlockRealmIndex);
        Assert.True(File.Exists(entry.EntryHtmlPath));
        Assert.True(File.Exists(Path.Combine(entry.DirectoryPath, "LivelyInfo.json")));
        Assert.True(File.Exists(Path.Combine(entry.DirectoryPath, "scene.js")));
        Assert.True(SceneManager.Validate(entry.Definition, out var errors), string.Join("; ", errors));
    }

    [Fact]
    public void WeatherAndDayNightEngines_PublishEvents()
    {
        var bus = new SceneEventBus();
        WeatherChangedEvent? lastWeather = null;
        DayNightChangedEvent? lastDay = null;
        using var s1 = bus.Subscribe<WeatherChangedEvent>(e => lastWeather = e);
        using var s2 = bus.Subscribe<DayNightChangedEvent>(e => lastDay = e);

        var weather = new WeatherEngine(bus);
        weather.SetWeather(WeatherKind.Thunder, 1.5, 1000);
        Assert.NotNull(lastWeather);
        Assert.Equal("Thunder", lastWeather!.WeatherId);
        Assert.Equal(1.5, lastWeather.Intensity);

        var dayNight = new DayNightEngine(bus);
        dayNight.SetMode(DayNightMode.Night, timestampMs: 2000);
        Assert.NotNull(lastDay);
        Assert.Equal("Night", lastDay!.Phase);
        Assert.Equal(22.5, dayNight.ResolveHour(DateTime.Now));
    }
}
