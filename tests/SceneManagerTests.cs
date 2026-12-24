using System.IO;
using System.Text.Json;
using Xunit;

namespace TienLinh.Tests;

public sealed class SceneManagerTests
{
    [Fact]
    public void SceneManager_LoadsAndValidatesThanhVanTienDao()
    {
        var manager = new SceneManager();
        int count = manager.Reload();
        Assert.True(count >= 1);

        var entry = manager.Find("thanh-van-tien-dao");
        Assert.NotNull(entry);
        Assert.Equal("Thanh Vân Tiên Đảo", entry!.Definition.Name);
        Assert.True(File.Exists(entry.EntryHtmlPath));
        Assert.True(File.Exists(Path.Combine(entry.DirectoryPath, "LivelyInfo.json")));
        Assert.True(File.Exists(Path.Combine(entry.DirectoryPath, "scene.js")));

        bool valid = SceneManager.Validate(entry.Definition, out var errors);
        Assert.True(valid, string.Join("; ", errors));
        Assert.Equal(9, entry.Definition.Layers.Count);
        Assert.Contains(entry.Definition.Spots, s => s.Kind == SceneSpotKind.Meditate);
        Assert.Contains(entry.Definition.Spots, s => s.Kind == SceneSpotKind.Sleep);
        Assert.Contains(entry.Definition.Spots, s => s.Kind == SceneSpotKind.SwordMount);
        Assert.NotEmpty(entry.Definition.IconSafeZones);
        Assert.NotEmpty(entry.Definition.FlightRoutes);
    }

    [Fact]
    public void SceneManager_ChecksRealmUnlock()
    {
        var manager = new SceneManager();
        var def = new SceneDefinition { Id = "test", Name = "Test", UnlockRealmIndex = 3 };
        Assert.False(manager.IsUnlocked(def, 2));
        Assert.True(manager.IsUnlocked(def, 3));
    }

    [Fact]
    public void SyncBridge_WritesSceneConfigJs()
    {
        string temp = Path.Combine(Path.GetTempPath(), "TienLinhSyncJs-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try
        {
            using var bridge = new WallpaperSyncBridge();
            bridge.Start();
            bridge.WriteSceneConfigJs(temp);

            string file = Path.Combine(temp, "sync-config.js");
            Assert.True(File.Exists(file));
            string content = File.ReadAllText(file);
            Assert.Contains(bridge.WebSocketUrl, content);
            Assert.Contains(bridge.Token, content);
        }
        finally
        {
            Directory.Delete(temp, true);
        }
    }
}
