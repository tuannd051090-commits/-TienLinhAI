#if NET10_0_OR_GREATER
using System.Collections.Concurrent;
using NAudio.Vorbis;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace TienLinh;

internal sealed class AudioManager : IDisposable
{
    public static AudioManager Shared { get; } = new();

    static readonly WaveFormat TargetFormat = WaveFormat.CreateIeeeFloatWaveFormat(48000, 2);
    static readonly HashSet<string> FrequentEvents = new(StringComparer.OrdinalIgnoreCase)
    {
        "click", "hover", "open_panel", "close_panel", "notification",
        "success", "error", "cultivation_start", "spirit_collect", "sword_fly", "lotus_bloom"
    };

    const int HoverThrottleMs = 180;
    const int SameEventDebounceMs = 60;
    const int MaxConcurrentSfx = 6;
    const int CacheIdleEvictSeconds = 120;

    readonly AudioManifest manifest = new();
    readonly ConcurrentDictionary<string, CachedSound> cache = new(StringComparer.OrdinalIgnoreCase);
    readonly ConcurrentDictionary<string, long> lastPlayedMs = new(StringComparer.OrdinalIgnoreCase);
    readonly List<AmbienceChannel> ambienceChannels = [];
    readonly object gate = new();

    WaveOut? outputDevice;
    MixingSampleProvider? mixer;
    AudioOptions options = new();
    string? currentAmbienceEvent;
    CancellationTokenSource? ambienceAutoStopCts;
    int activeSfxCount;
    bool initialized;
    bool disposed;

    public bool TestingMuted { get; set; }
    public AudioManifest Manifest => manifest;
    public AudioOptions Options => options;
    public string? CurrentAmbienceEvent { get { lock (gate) return currentAmbienceEvent; } }
    public int CachedSoundCount => cache.Count;

    public void Initialize(AudioOptions? audioOptions = null, string? audioRoot = null)
    {
        lock (gate)
        {
            if (disposed) return;
            options = audioOptions ?? new AudioOptions();
            manifest.Load(audioRoot);

            if (!initialized)
            {
                initialized = true;
                try
                {
                    mixer = new MixingSampleProvider(TargetFormat) { ReadFully = true };
                    outputDevice = new WaveOut();
                    outputDevice.Init(mixer);
                    outputDevice.Play();
                }
                catch
                {
                    // Gracefully degrade on systems without an audio output device
                    outputDevice?.Dispose();
                    outputDevice = null;
                    mixer = null;
                }
            }
        }

        _ = Task.Run(PreloadFrequentEffects);
    }

    public void UpdateOptions(AudioOptions audioOptions)
    {
        lock (gate)
        {
            options = audioOptions;
            RefreshAmbienceVolumesLocked();
        }
    }

    public void RefreshVolumes()
    {
        lock (gate)
        {
            RefreshAmbienceVolumesLocked();
        }
    }

    void RefreshAmbienceVolumesLocked()
    {
        double vol = options.EffectiveVolume(AudioCategory.Ambience, 0.4);
        bool enabled = !TestingMuted && vol > 0.001;
        foreach (var ch in ambienceChannels)
        {
            ch.SetTargetVolume((float)vol);
            if (!enabled && ch.IsActiveTarget)
                ch.FadeOut(0.4);
        }
        if (!enabled)
            currentAmbienceEvent = null;
    }

    void PreloadFrequentEffects()
    {
        foreach (string ev in FrequentEvents)
        {
            if (disposed) return;
            if (manifest.TryGetEvent(ev, out _, out var path) && path.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
            {
                GetOrLoadSound(ev, path);
            }
        }
    }

    CachedSound? GetOrLoadSound(string eventKey, string fullPath)
    {
        if (cache.TryGetValue(eventKey, out var existing))
        {
            existing.Touch();
            return existing;
        }

        try
        {
            var loaded = CachedSound.LoadWav(fullPath, TargetFormat);
            cache[eventKey] = loaded;
            return loaded;
        }
        catch
        {
            return null;
        }
    }

    public void PlayStartup() => Play("startup");
    public void PlayClick() => Play("click");
    public void PlayHover() => Play("hover");
    public void PlayOpenPanel() => Play("open_panel");
    public void PlayClosePanel() => Play("close_panel");
    public void PlayNotification() => Play("notification");
    public void PlaySuccess() => Play("success");
    public void PlayError() => Play("error");

    public bool Play(string? eventName, double volumeScale = 1.0)
    {
        if (disposed || TestingMuted || string.IsNullOrWhiteSpace(eventName)) return false;
        if (!manifest.TryGetEvent(eventName, out var entry, out var fullPath)) return false;

        if (entry.Category == AudioCategory.Ambience)
        {
            SetAmbience(entry.Event, 1.5, autoStopAfterSeconds: 15);
            return true;
        }

        double effVol = options.EffectiveVolume(entry.Category, entry.SuggestedVolume) * AudioOptions.Clamp01(volumeScale);
        if (effVol <= 0.001) return false;

        long now = Environment.TickCount64;
        int minInterval = entry.Event.Equals("hover", StringComparison.OrdinalIgnoreCase)
            ? HoverThrottleMs
            : SameEventDebounceMs;

        if (lastPlayedMs.TryGetValue(entry.Event, out long prev) && now - prev < minInterval)
            return false;

        if (Volatile.Read(ref activeSfxCount) >= MaxConcurrentSfx)
            return false;

        lastPlayedMs[entry.Event] = now;

        if (mixer == null || outputDevice == null) return false;

        var sound = GetOrLoadSound(entry.Event, fullPath);
        if (sound == null) return false;

        var voice = new SfxSampleProvider(sound, (float)effVol, () => Interlocked.Decrement(ref activeSfxCount));
        Interlocked.Increment(ref activeSfxCount);
        mixer.AddMixerInput(voice);
        return true;
    }

    public void PlayDelayed(string eventName, int delayMs, CancellationToken ct = default)
    {
        if (delayMs <= 0)
        {
            Play(eventName);
            return;
        }

        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(delayMs, ct).ConfigureAwait(false);
                if (!ct.IsCancellationRequested)
                    Play(eventName);
            }
            catch (OperationCanceledException)
            {
            }
        }, ct);
    }

    public void SetAmbience(string? eventName, double crossfadeSeconds = 1.5, double? autoStopAfterSeconds = null)
    {
        if (disposed) return;
        double fade = Math.Clamp(crossfadeSeconds, 0.2, 3.0);
        CancellationTokenSource? newAutoStopCts = null;

        lock (gate)
        {
            ambienceChannels.RemoveAll(c => c.IsCompleted);
            ambienceAutoStopCts?.Cancel();
            ambienceAutoStopCts?.Dispose();
            ambienceAutoStopCts = null;

            if (TestingMuted || !options.IsCategoryEnabled(AudioCategory.Ambience) || options.AmbienceVolume <= 0.001)
            {
                foreach (var ch in ambienceChannels)
                    ch.FadeOut(0.4);
                currentAmbienceEvent = null;
                return;
            }

            if (string.IsNullOrWhiteSpace(eventName))
            {
                foreach (var ch in ambienceChannels)
                    ch.FadeOut(fade);
                currentAmbienceEvent = null;
                return;
            }

            if (!manifest.TryGetEvent(eventName, out var entry, out var fullPath) ||
                entry.Category != AudioCategory.Ambience)
            {
                return;
            }

            if (string.Equals(currentAmbienceEvent, entry.Event, StringComparison.OrdinalIgnoreCase) &&
                ambienceChannels.Any(c => c.IsActiveTarget))
            {
                double v = options.EffectiveVolume(AudioCategory.Ambience, entry.SuggestedVolume);
                foreach (var ch in ambienceChannels.Where(c => c.IsActiveTarget))
                    ch.SetTargetVolume((float)v);
            }
            else
            {
                foreach (var ch in ambienceChannels)
                    ch.FadeOut(fade);

                currentAmbienceEvent = entry.Event;
                if (mixer == null || outputDevice == null) return;

                try
                {
                    double targetVol = options.EffectiveVolume(AudioCategory.Ambience, entry.SuggestedVolume);
                    var channel = new AmbienceChannel(fullPath, TargetFormat, (float)targetVol, fade);
                    ambienceChannels.Add(channel);
                    mixer.AddMixerInput(channel);
                }
                catch
                {
                    currentAmbienceEvent = null;
                    return;
                }
            }

            if (autoStopAfterSeconds is double stopSec && stopSec > 0)
            {
                newAutoStopCts = new CancellationTokenSource();
                ambienceAutoStopCts = newAutoStopCts;
            }
        }

        if (newAutoStopCts != null && autoStopAfterSeconds is double delaySec)
        {
            var token = newAutoStopCts.Token;
            _ = Task.Run(async () =>
            {
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(delaySec), token).ConfigureAwait(false);
                    if (!token.IsCancellationRequested)
                        SetAmbience(null, fade);
                }
                catch (OperationCanceledException)
                {
                }
            }, token);
        }
    }

    public void TrimUnusedCache()
    {
        long now = Environment.TickCount64;
        long maxIdleMs = CacheIdleEvictSeconds * 1000L;
        foreach (var kv in cache)
        {
            if (FrequentEvents.Contains(kv.Key)) continue;
            if (now - kv.Value.LastUsedMs > maxIdleMs)
                cache.TryRemove(kv.Key, out _);
        }
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (disposed) return;
            disposed = true;
            ambienceAutoStopCts?.Cancel();
            ambienceAutoStopCts?.Dispose();
            ambienceAutoStopCts = null;
            currentAmbienceEvent = null;
            foreach (var ch in ambienceChannels)
                ch.ForceStop();
            ambienceChannels.Clear();
            outputDevice?.Stop();
            outputDevice?.Dispose();
            outputDevice = null;
            mixer = null;
            cache.Clear();
        }
    }

    sealed class CachedSound
    {
        public float[] Data { get; }
        public WaveFormat WaveFormat { get; }
        public long LastUsedMs { get; private set; }

        CachedSound(float[] data, WaveFormat format)
        {
            Data = data;
            WaveFormat = format;
            LastUsedMs = Environment.TickCount64;
        }

        public void Touch() => LastUsedMs = Environment.TickCount64;

        public static CachedSound LoadWav(string path, WaveFormat targetFormat)
        {
            using var reader = new AudioFileReader(path);
            ISampleProvider provider = reader;
            if (provider.WaveFormat.Channels == 1 && targetFormat.Channels == 2)
                provider = new MonoToStereoSampleProvider(provider);
            if (provider.WaveFormat.SampleRate != targetFormat.SampleRate)
                provider = new WdlResamplingSampleProvider(provider, targetFormat.SampleRate);

            var samples = new List<float>((int)(reader.Length / 2));
            var buffer = new float[targetFormat.SampleRate * targetFormat.Channels / 4];
            int read;
            while ((read = provider.Read(buffer.AsSpan())) > 0)
            {
                for (int i = 0; i < read; i++)
                    samples.Add(buffer[i]);
            }
            return new CachedSound([.. samples], targetFormat);
        }
    }

    sealed class SfxSampleProvider(CachedSound sound, float volume, Action onComplete) : ISampleProvider
    {
        int position;
        int completed;

        public WaveFormat WaveFormat => sound.WaveFormat;

        public int Read(float[] buffer, int offset, int count) =>
            Read(buffer.AsSpan(offset, count));

        public int Read(Span<float> buffer)
        {
            int available = sound.Data.Length - position;
            int toCopy = Math.Min(available, buffer.Length);
            for (int i = 0; i < toCopy; i++)
                buffer[i] = sound.Data[position + i] * volume;

            position += toCopy;
            if (toCopy < buffer.Length && Interlocked.Exchange(ref completed, 1) == 0)
                onComplete();

            return toCopy;
        }
    }

    sealed class AmbienceChannel : ISampleProvider
    {
        readonly VorbisWaveReader reader;
        readonly ISampleProvider source;
        readonly object chGate = new();
        float targetVolume;
        float currentGain;
        float startGain;
        float endGain;
        long fadeSamplesTotal;
        long fadeSamplesDone;
        bool fadingOut;
        bool stopped;

        public bool IsActiveTarget { get { lock (chGate) return !fadingOut && !stopped; } }
        public bool IsCompleted { get { lock (chGate) return stopped; } }
        public WaveFormat WaveFormat { get; }

        public AmbienceChannel(string oggPath, WaveFormat targetFormat, float targetVol, double fadeInSeconds)
        {
            reader = new VorbisWaveReader(oggPath);
            ISampleProvider sp = reader.ToSampleProvider();
            if (sp.WaveFormat.Channels == 1 && targetFormat.Channels == 2)
                sp = new MonoToStereoSampleProvider(sp);
            if (sp.WaveFormat.SampleRate != targetFormat.SampleRate)
                sp = new WdlResamplingSampleProvider(sp, targetFormat.SampleRate);

            source = sp;
            WaveFormat = targetFormat;
            targetVolume = targetVol;
            currentGain = 0f;
            startGain = 0f;
            endGain = 1f;
            fadeSamplesTotal = Math.Max(1, (long)(fadeInSeconds * targetFormat.SampleRate * targetFormat.Channels));
            fadeSamplesDone = 0;
        }

        public void SetTargetVolume(float vol)
        {
            lock (chGate)
            {
                targetVolume = Math.Clamp(vol, 0f, 1f);
            }
        }

        public void FadeOut(double seconds)
        {
            lock (chGate)
            {
                if (stopped || fadingOut) return;
                fadingOut = true;
                startGain = currentGain;
                endGain = 0f;
                fadeSamplesTotal = Math.Max(1, (long)(seconds * WaveFormat.SampleRate * WaveFormat.Channels));
                fadeSamplesDone = 0;
            }
        }

        public void ForceStop()
        {
            lock (chGate)
            {
                if (stopped) return;
                stopped = true;
                reader.Dispose();
            }
        }

        public int Read(float[] buffer, int offset, int count) =>
            Read(buffer.AsSpan(offset, count));

        public int Read(Span<float> buffer)
        {
            lock (chGate)
            {
                if (stopped) return 0;

                int totalRead = 0;
                while (totalRead < buffer.Length)
                {
                    int read = source.Read(buffer[totalRead..]);
                    if (read == 0)
                    {
                        reader.Position = 0;
                        read = source.Read(buffer[totalRead..]);
                        if (read == 0) break;
                    }
                    totalRead += read;
                }

                for (int i = 0; i < totalRead; i++)
                {
                    if (fadeSamplesDone < fadeSamplesTotal)
                    {
                        float t = (float)fadeSamplesDone / fadeSamplesTotal;
                        currentGain = startGain + (endGain - startGain) * t;
                        fadeSamplesDone++;
                    }
                    else
                    {
                        currentGain = endGain;
                        if (fadingOut)
                        {
                            stopped = true;
                            reader.Dispose();
                            return i;
                        }
                    }

                    buffer[i] *= currentGain * targetVolume;
                }

                return totalRead;
            }
        }
    }
}
#endif
