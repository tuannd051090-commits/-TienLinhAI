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
        Assert.True(File.Exists(Path.Combine(entry.DirectoryPath, "background.mp4")));
        Assert.True(File.Exists(Path.Combine(entry.DirectoryPath, "background.png")));
        Assert.True(File.Exists(Path.Combine(entry.DirectoryPath, "scene-draft.json")));
        Assert.True(SceneManager.Validate(entry.Definition, out var errors), string.Join("; ", errors));

        string html = File.ReadAllText(entry.EntryHtmlPath);
        Assert.Contains("background.mp4", html);
        Assert.Contains("background.png", html);
        Assert.Contains("autoplay", html);
        Assert.Contains("muted", html);
        Assert.Contains("loop", html);

        var nav = new SceneNavigationEngine();
        Assert.NotNull(nav.FindRandomSpot(entry.Definition, SceneSpotKind.Stand, new Random(1)));
        Assert.NotNull(nav.FindRandomSpot(entry.Definition, SceneSpotKind.Sit, new Random(1)));
        Assert.NotNull(nav.FindRandomSpot(entry.Definition, SceneSpotKind.Read, new Random(1)));
        Assert.NotNull(nav.FindRandomSpot(entry.Definition, SceneSpotKind.Meditate, new Random(1)));
        Assert.NotNull(nav.FindRandomSpot(entry.Definition, SceneSpotKind.Sleep, new Random(1)));
        Assert.NotNull(nav.FindRandomSpot(entry.Definition, SceneSpotKind.SwordMount, new Random(1)));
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
