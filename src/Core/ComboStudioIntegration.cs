using System.Text.Json;
using System.Text.RegularExpressions;

namespace TienLinh;

public sealed record ComboTimelineSlot(
    int Index,
    string ActionId,
    string DisplayName,
    long StartMs,
    long EndMs,
    string EnvironmentEffect
);

public sealed record ComboTriggerContext(
    DateTime LocalNow,
    long MonotonicMs,
    bool IsIdle,
    bool TaskJustCompleted,
    bool RealmJustBrokeThrough,
    int RandomRoll0To99
);

public static class ComboStudioIntegration
{
    public const int MaxImportBytes = 64 * 1024;
    public const int MaxStepsPerCombo = 32;

    static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static IReadOnlyList<ComboTimelineSlot> ComputeTimelineSlots(ComboSequence seq)
    {
        var slots = new List<ComboTimelineSlot>(seq.Steps.Count);
        long cursor = 0;
        for (int i = 0; i < seq.Steps.Count; i++)
        {
            var norm = ActionRegistry.Normalize(seq.Steps[i]);
            var def = ActionRegistry.Find(norm.ActionId);
            long dur = (long)Math.Max(250, norm.DurationMs / norm.Speed);
            slots.Add(new ComboTimelineSlot(
                i,
                norm.ActionId,
                def?.DisplayName ?? norm.ActionId,
                cursor,
                cursor + dur,
                norm.EnvironmentEffect));
            cursor += dur;
        }
        return slots;
    }

    public static string ExportJson(ComboSequence seq)
    {
        var sanitized = SanitizeSequence(seq);
        return JsonSerializer.Serialize(sanitized, JsonOptions);
    }

    public static bool TryImportJson(string rawJson, out ComboSequence? sequence, out string? error)
    {
        sequence = null;
        error = null;

        if (string.IsNullOrWhiteSpace(rawJson))
        {
            error = "Nội dung cấu hình combo trống.";
            return false;
        }
        if (System.Text.Encoding.UTF8.GetByteCount(rawJson) > MaxImportBytes)
        {
            error = "Tệp combo vượt quá giới hạn 64 KB.";
            return false;
        }

        // Reject suspicious script/code-injection tokens in untrusted combo files
        if (Regex.IsMatch(rawJson, @"<\s*script|javascript:|file://|\\\\", RegexOptions.IgnoreCase))
        {
            error = "Cấu hình combo chứa nội dung không an toàn.";
            return false;
        }

        try
        {
            var parsed = JsonSerializer.Deserialize<ComboSequence>(rawJson, JsonOptions);
            if (parsed == null || parsed.Steps == null || parsed.Steps.Count == 0)
            {
                error = "Combo không có bước hành động hợp lệ.";
                return false;
            }
            if (parsed.Steps.Count > MaxStepsPerCombo)
            {
                error = $"Combo vượt quá tối đa {MaxStepsPerCombo} bước.";
                return false;
            }

            foreach (var step in parsed.Steps)
            {
                if (ActionRegistry.Find(step.ActionId) == null)
                {
                    error = $"Hành động không được hỗ trợ: {step.ActionId}";
                    return false;
                }
            }

            sequence = SanitizeSequence(parsed);
            sequence.Id = Guid.NewGuid().ToString("N")[..8];
            sequence.LastRunYmd = "";
            sequence.LastTriggeredMs = 0;
            return true;
        }
        catch (JsonException)
        {
            error = "Định dạng JSON combo không hợp lệ.";
            return false;
        }
    }

    public static ComboSequence SanitizeSequence(ComboSequence source)
    {
        string safeName = string.IsNullOrWhiteSpace(source.Name) ? "Combo nhập" : source.Name.Trim();
        if (safeName.Length > 60) safeName = safeName[..60];

        return new ComboSequence
        {
            Id = string.IsNullOrWhiteSpace(source.Id) ? Guid.NewGuid().ToString("N")[..8] : source.Id.Trim(),
            Name = safeName,
            Enabled = source.Enabled,
            AutoScheduleHHmm = Regex.IsMatch(source.AutoScheduleHHmm ?? "", @"^\d{2}:\d{2}$") ? (source.AutoScheduleHHmm ?? "") : "",
            TriggerMode = source.TriggerMode,
            IntervalMinutes = Math.Clamp(source.IntervalMinutes <= 0 ? 30 : source.IntervalMinutes, 1, 1440),
            RandomChancePercent = Math.Clamp(source.RandomChancePercent, 1, 100),
            Steps = source.Steps.Take(MaxStepsPerCombo).Select(ActionRegistry.Normalize).ToList()
        };
    }

    public static ComboSequence? EvaluateAutoTriggers(IEnumerable<ComboSequence> sequences, ComboTriggerContext ctx)
    {
        foreach (var seq in sequences)
        {
            if (!seq.Enabled || seq.Steps.Count == 0) continue;

            switch (seq.TriggerMode)
            {
                case ComboTriggerMode.ScheduledTime:
                    if (ActionRegistry.IsDueSchedule(seq, ctx.LocalNow))
                        return seq;
                    break;
                case ComboTriggerMode.Hourly:
                    if (ctx.LocalNow.Minute == 0 && (ctx.MonotonicMs - seq.LastTriggeredMs) >= 60_000)
                        return seq;
                    break;
                case ComboTriggerMode.IntervalMinutes:
                    if ((ctx.MonotonicMs - seq.LastTriggeredMs) >= Math.Max(1, seq.IntervalMinutes) * 60_000L)
                        return seq;
                    break;
                case ComboTriggerMode.OnIdle:
                    if (ctx.IsIdle && (ctx.MonotonicMs - seq.LastTriggeredMs) >= 180_000L)
                        return seq;
                    break;
                case ComboTriggerMode.OnTaskCompleted:
                    if (ctx.TaskJustCompleted)
                        return seq;
                    break;
                case ComboTriggerMode.OnRealmBreakthrough:
                    if (ctx.RealmJustBrokeThrough)
                        return seq;
                    break;
                case ComboTriggerMode.RandomChance:
                    if ((ctx.MonotonicMs - seq.LastTriggeredMs) >= 120_000L && ctx.RandomRoll0To99 < seq.RandomChancePercent)
                        return seq;
                    break;
            }
        }
        return null;
    }
}
