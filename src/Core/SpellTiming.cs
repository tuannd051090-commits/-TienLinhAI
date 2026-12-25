namespace TienLinh;

/// <summary>
/// Maps spell elapsed time to character sprite-sheet keyframe indices so poses match VFX phases.
/// </summary>
public static class SpellKeyframeTiming
{
    public static int ResolveKeyframe(string spellId, double elapsedMs, int durationMs)
    {
        double u = Math.Clamp(elapsedMs / Math.Max(1, durationMs), 0, 0.999);
        if (string.Equals(spellId, "WanJian", StringComparison.OrdinalIgnoreCase))
        {
            return u < 0.12 ? 0 : u < 0.28 ? 1 : u < 0.47 ? 2 : u < 0.64 ? 3 : u < 0.88 ? 4 : 5;
        }
        if (string.Equals(spellId, "ZiXiao", StringComparison.OrdinalIgnoreCase))
        {
            // Synced with cast-hand-seal.png (6 frames) and ZiXiao phases (strikeAtMs = 2060 / 4900):
            // 0: Dẫn lôi | 1: Mây lôi hội tụ | 2: Kết ấn | 3: Tụ điện | 4: Thiên lôi giáng thế | 5: Lôi quang tan dần
            return u < 0.11 ? 0 : u < 0.235 ? 1 : u < 0.327 ? 2 : u < 0.420 ? 3 : u < 0.663 ? 4 : 5;
        }
        return Math.Min(5, (int)(u * 6));
    }
}
