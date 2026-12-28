using System;
using System.IO;
using System.Linq;
using Xunit;

namespace TienLinh.Tests;

public class AudioTests
{
    [Fact]
    public void AudioManifest_LoadsAll31EventsAndVerifiesFiles()
    {
        var manifest = new AudioManifest();
        int count = manifest.Load();

        Assert.Equal(31, count);
        Assert.Equal(8, manifest.Events.Values.Count(e => e.Category == AudioCategory.Ui));
        Assert.Equal(8, manifest.Events.Values.Count(e => e.Category == AudioCategory.Cultivation));
        Assert.Equal(10, manifest.Events.Values.Count(e => e.Category == AudioCategory.Skill));
        Assert.Equal(5, manifest.Events.Values.Count(e => e.Category == AudioCategory.Ambience));

        foreach (var ev in manifest.Events.Keys)
        {
            Assert.True(manifest.TryGetEvent(ev, out var entry, out var fullPath), $"Missing audio event '{ev}'");
            Assert.True(File.Exists(fullPath), $"Missing audio file for '{ev}': {fullPath}");

            if (entry.Category == AudioCategory.Ambience)
                Assert.EndsWith(".ogg", fullPath, StringComparison.OrdinalIgnoreCase);
            else
                Assert.EndsWith(".wav", fullPath, StringComparison.OrdinalIgnoreCase);
        }

        // Alias check: cultivation_loop -> immortal_cave
        Assert.True(manifest.TryGetEvent("cultivation_loop", out var aliasEntry, out var aliasPath));
        Assert.Equal("immortal_cave", aliasEntry.Event);
        Assert.True(File.Exists(aliasPath));
    }

    [Theory]
    [InlineData("lien-hoa-linh-tri", false, false, true, "lotus_pond")]
    [InlineData("thanh-van-tien-dao", false, false, true, "mountain_sanctuary")]
    [InlineData("thien-kiep-linh-son", false, false, true, "mountain_sanctuary")]
    [InlineData("nguyet-cung-tien-canh", false, false, true, "celestial_palace")]
    [InlineData("truc-lam-tinh-vien", false, false, true, "immortal_cave")]
    [InlineData("lien-hoa-linh-tri", true, true, true, "night_cultivation")]
    [InlineData(null, true, false, false, "cultivation_loop")]
    [InlineData(null, false, false, false, null)]
    public void AudioSceneMapper_ResolvesExpectedAmbience(
        string? sceneId,
        bool isCultivating,
        bool isNight,
        bool sceneActive,
        string? expected)
    {
        var actual = AudioSceneMapper.ResolveAmbienceEvent(sceneId, isCultivating, isNight, sceneActive);
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("WanJian", "ten_thousand_swords")]
    [InlineData("ZiXiao", "heavenly_thunder")]
    [InlineData("FaXiang", "lotus_shield")]
    [InlineData("sword_qi", "sword_qi")]
    [InlineData("ice_wind", "ice_wind")]
    [InlineData("fireball", "fireball")]
    [InlineData("barrier", "barrier")]
    [InlineData("teleport", "teleport")]
    [InlineData("spirit_beast", "spirit_beast")]
    [InlineData("spirit_heal", "spirit_heal")]
    public void AudioSceneMapper_ResolvesSpellEvents(string input, string expected)
    {
        Assert.Equal(expected, AudioSceneMapper.ResolveSpellAudioEvent(input));
    }

    [Fact]
    public void AudioOptions_EffectiveVolumeClampsAndRespectsMutes()
    {
        var opt = new AudioOptions
        {
            Enabled = true,
            MasterVolume = 0.8,
            UiVolume = 0.5,
            AmbienceVolume = 1.5 // should clamp to 1.0
        };

        Assert.Equal(0.4, opt.EffectiveVolume(AudioCategory.Ui, 1.0), precision: 3);
        Assert.Equal(0.32, opt.EffectiveVolume(AudioCategory.Ambience, 0.4), precision: 3);

        opt.UiEnabled = false;
        Assert.Equal(0, opt.EffectiveVolume(AudioCategory.Ui, 1.0));

        opt.UiEnabled = true;
        opt.Enabled = false;
        Assert.Equal(0, opt.EffectiveVolume(AudioCategory.Ui, 1.0));
        Assert.Equal(0, opt.EffectiveVolume(AudioCategory.Skill, 1.0));
    }

    [Fact]
    public void Store_PersistsAudioOptionsAcrossRestart()
    {
        string tempDb = Path.Combine(Path.GetTempPath(), $"tienlinh-audio-{Guid.NewGuid():N}.db");
        try
        {
            using (var store = new Store(tempDb))
            {
                var p = store.Load();
                p.Audio.Enabled = false;
                p.Audio.MasterVolume = 0.42;
                p.Audio.AmbienceVolume = 0.33;
                p.Audio.UiVolume = 0.55;
                p.Audio.CultivationVolume = 0.66;
                p.Audio.SkillVolume = 0.77;
                store.Save(p);
            }

            using (var store2 = new Store(tempDb))
            {
                var loaded = store2.Load();
                Assert.False(loaded.Audio.Enabled);
                Assert.Equal(0.42, loaded.Audio.MasterVolume, precision: 2);
                Assert.Equal(0.33, loaded.Audio.AmbienceVolume, precision: 2);
                Assert.Equal(0.55, loaded.Audio.UiVolume, precision: 2);
                Assert.Equal(0.66, loaded.Audio.CultivationVolume, precision: 2);
                Assert.Equal(0.77, loaded.Audio.SkillVolume, precision: 2);
            }
        }
        finally
        {
            try { File.Delete(tempDb); } catch { }
        }
    }

    [Fact]
    public void AudioManager_InitializesAndTransitionsGracefullyWhenMuted()
    {
        using var mgr = new AudioManager { TestingMuted = true };
        mgr.Initialize(new AudioOptions());
        Assert.Equal(31, mgr.Manifest.Events.Count);

        mgr.PlayStartup();
        mgr.PlayClick();
        mgr.PlayHover();
        mgr.SetAmbience("lotus_pond", 1.5, autoStopAfterSeconds: 0.2);
        mgr.SetAmbience("celestial_palace", 1.5, autoStopAfterSeconds: 10);
        mgr.SetAmbience(null, 0.5);
        mgr.TrimUnusedCache();
    }

    [Fact]
    public void AudioFiles_All26WavAnd5OggDecodeCleanly()
    {
        var manifest = new AudioManifest();
        Assert.Equal(31, manifest.Load());

        foreach (var (ev, entry) in manifest.Events)
        {
            Assert.True(manifest.TryGetEvent(ev, out _, out var path));
            if (entry.Category == AudioCategory.Ambience)
            {
                using var vorbis = new NAudio.Vorbis.VorbisWaveReader(path);
                Assert.Equal(48000, vorbis.WaveFormat.SampleRate);
                Assert.Equal(2, vorbis.WaveFormat.Channels);
                var buf = new float[2048];
                int read = vorbis.Read(buf, 0, buf.Length);
                Assert.True(read > 0, $"OGG '{ev}' returned 0 samples");
            }
            else
            {
                using var reader = new NAudio.Wave.AudioFileReader(path);
                Assert.Equal(48000, reader.WaveFormat.SampleRate);
                Assert.Equal(2, reader.WaveFormat.Channels);
                var buf = new float[2048];
                int read = reader.Read(buf.AsSpan());
                Assert.True(read > 0, $"WAV '{ev}' returned 0 samples");
            }
        }
    }
}
