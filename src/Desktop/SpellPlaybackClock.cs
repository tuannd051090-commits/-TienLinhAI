namespace TienLinh;

/// <summary>Advances a cast only when its next visual frame is requested.</summary>
internal sealed class SpellPlaybackClock
{
    internal const int MaxFrameStepMs=75;
    long lastFrameMs;
    internal long ElapsedMs {get;private set;}
    internal void Start(long now)
    {
        lastFrameMs=now;
        ElapsedMs=0;
    }
    internal long Advance(long now,int durationMs)
    {
        long delta=Math.Clamp(now-lastFrameMs,0,MaxFrameStepMs);
        lastFrameMs=Math.Max(lastFrameMs,now);
        ElapsedMs=Math.Min(durationMs,ElapsedMs+delta);
        return ElapsedMs;
    }
}
