namespace TienLinh;

public enum ActionCategory
{
    Concept,
    Spell,
    Basic
}

public sealed record ActionDefinition(
    string Id,
    string DisplayName,
    ActionCategory Category,
    int DefaultDurationMs,
    int MinDurationMs,
    int MaxDurationMs,
    double DefaultRangeH,
    double DefaultSpeed,
    bool SupportsVfx,
    string DefaultVfxStyle
);

public enum ComboTriggerMode
{
    Manual,
    ScheduledTime,
    Hourly,
    IntervalMinutes,
    OnIdle,
    OnTaskCompleted,
    OnRealmBreakthrough,
    RandomChance
}

public sealed class ComboStep
{
    public string ActionId { get; set; } = "CastHandSeal";
    public int DurationMs { get; set; } = 2000;
    public double Speed { get; set; } = 1.0;
    public double RangeH { get; set; } = 1.6;
    public bool VfxEnabled { get; set; } = true;
    public string VfxStyle { get; set; } = "default";
    public string Expression { get; set; } = "Auto";
    public string Artifact { get; set; } = "Default";
    public int SwordCount { get; set; } = 8;
    public double Acceleration { get; set; } = 1.0;
    public string AuraColor { get; set; } = "#b894ff";
    public double AuraDensity { get; set; } = 1.0;
    public string EnvironmentEffect { get; set; } = "None";
    public string SoundEffect { get; set; } = "None";
}

public sealed class ComboSequence
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = "Chuỗi chiêu mới";
    public List<ComboStep> Steps { get; set; } = [];
    public string AutoScheduleHHmm { get; set; } = "";
    public bool Enabled { get; set; } = true;
    public string LastRunYmd { get; set; } = "";
    public ComboTriggerMode TriggerMode { get; set; } = ComboTriggerMode.ScheduledTime;
    public int IntervalMinutes { get; set; } = 30;
    public int RandomChancePercent { get; set; } = 15;
    public long LastTriggeredMs { get; set; }
}

public static class ActionRegistry
{
    static readonly ActionDefinition[] definitions =
    [
        // 5 hành động mới từ ThanhY-ActionConcept-V1
        new("RunBell", "Chạy lắc chuông", ActionCategory.Concept, 2800, 800, 15000, 2.4, 1.0, true, "default"),
        new("ReadCalendar", "Đọc Lịch", ActionCategory.Concept, 2400, 1000, 12000, 1.2, 1.0, true, "default"),
        new("WriteNotes", "Ngồi ghi chép", ActionCategory.Concept, 2600, 1000, 15000, 1.0, 1.0, true, "default"),
        new("CastHandSeal", "Kết ấn tụ khí", ActionCategory.Concept, 2000, 600, 8000, 1.8, 1.0, true, "default"),
        new("SummonSword", "Triệu hồi linh kiếm", ActionCategory.Concept, 3200, 1200, 10000, 2.8, 1.0, true, "sword"),
        new("ReadBook", "Ngồi đọc sách", ActionCategory.Concept, 3000, 1000, 15000, 1.0, 1.0, true, "default"),
        new("WaveHello", "Vẫy tay chào", ActionCategory.Concept, 1600, 800, 6000, 1.0, 1.0, true, "default"),
        new("PeekWindow", "Ló đầu mép cửa sổ", ActionCategory.Concept, 2400, 1000, 12000, 1.0, 1.0, true, "default"),

        // Tuyệt kỹ
        new("WanJian", "Vạn Kiếm Quy Tông", ActionCategory.Spell, SpellKeyframeTiming.SwordDurationMs, 2500, 12000, 3.7, 1.0, true, "sword"),
        new("ZiXiao", "Tử Tiêu Thần Lôi", ActionCategory.Spell, SpellKeyframeTiming.ThunderDurationMs, 2000, 12000, 3.0, 1.0, true, "lightning"),
        new("FaXiang", "Thiên Địa Pháp Tướng", ActionCategory.Spell, 6500, 3000, 15000, 3.2, 1.0, true, "lotus"),

        new("BingJing", "Băng Tinh Trận", ActionCategory.Spell, 5400, 2000, 12000, 4.15, 1.0, true, "default"),
        new("LiuHuo", "Liệt Hỏa Lưu Tinh", ActionCategory.Spell, SpellKeyframeTiming.FireDurationMs, 2000, 12000, 4.45, 1.0, true, "default"),
        new("JinZhong", "Kim Chung Hộ Thể", ActionCategory.Spell, 5200, 2000, 12000, 2.0, 1.0, true, "default"),
        new("BeiDou", "Bắc Đẩu Tinh Đồ", ActionCategory.Spell, 4900, 2000, 12000, 2.0, 1.0, true, "default"),
        new("LianHua", "Liên Hoa Hồi Xuân", ActionCategory.Spell, 5500, 2000, 12000, 2.0, 1.0, true, "default"),

        // Hành động cơ bản
        new("Idle", "Đứng yên", ActionCategory.Basic, 1500, 500, 10000, 1.0, 1.0, true, "default"),
        new("Walk", "Đi bộ", ActionCategory.Basic, 2000, 600, 10000, 1.8, 1.0, true, "default"),
        new("Run", "Chạy nhanh", ActionCategory.Basic, 1800, 600, 10000, 2.8, 1.2, true, "default"),
        new("Fly", "Ngự kiếm phi hành", ActionCategory.Basic, 2400, 800, 12000, 3.2, 1.0, true, "sword"),
        new("Meditation", "Thiền định", ActionCategory.Basic, 3000, 1000, 20000, 1.4, 1.0, true, "lotus"),
        new("Magic", "Thi triển pháp thuật", ActionCategory.Basic, 2600, 800, 10000, 2.0, 1.0, true, "default"),
        new("Happy", "Vui vẻ", ActionCategory.Basic, 1800, 600, 8000, 1.2, 1.0, true, "default")
    ];

    static readonly Dictionary<string, ActionDefinition> byId =
        definitions.ToDictionary(d => d.Id, StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyList<ActionDefinition> All => definitions;

    public static ActionDefinition? Find(string? id) =>
        !string.IsNullOrWhiteSpace(id) && byId.TryGetValue(id.Trim(), out var def) ? def : null;

    public static ComboStep CreateDefaultStep(string actionId)
    {
        var def = Find(actionId) ?? byId["CastHandSeal"];
        return new ComboStep
        {
            ActionId = def.Id,
            DurationMs = def.DefaultDurationMs,
            Speed = def.DefaultSpeed,
            RangeH = def.DefaultRangeH,
            VfxEnabled = def.SupportsVfx,
            VfxStyle = def.DefaultVfxStyle
        };
    }

    public static ComboStep Normalize(ComboStep step)
    {
        var def = Find(step.ActionId) ?? byId["CastHandSeal"];
        return new ComboStep
        {
            ActionId = def.Id,
            DurationMs = Math.Clamp(step.DurationMs, def.MinDurationMs, def.MaxDurationMs),
            Speed = Math.Clamp(step.Speed, 0.25, 3.0),
            RangeH = Math.Clamp(step.RangeH, 0.5, 5.0),
            VfxEnabled = step.VfxEnabled,
            VfxStyle = string.IsNullOrWhiteSpace(step.VfxStyle) ? def.DefaultVfxStyle : step.VfxStyle,
            Expression = string.IsNullOrWhiteSpace(step.Expression) ? "Auto" : step.Expression.Trim(),
            Artifact = string.IsNullOrWhiteSpace(step.Artifact) ? "Default" : step.Artifact.Trim(),
            SwordCount = Math.Clamp(step.SwordCount <= 0 ? 8 : step.SwordCount, 1, 36),
            Acceleration = Math.Clamp(step.Acceleration <= 0 ? 1.0 : step.Acceleration, 0.2, 3.0),
            AuraColor = IsValidHexColor(step.AuraColor) ? step.AuraColor : "#b894ff",
            AuraDensity = Math.Clamp(step.AuraDensity <= 0 ? 1.0 : step.AuraDensity, 0.1, 2.0),
            EnvironmentEffect = string.IsNullOrWhiteSpace(step.EnvironmentEffect) ? "None" : step.EnvironmentEffect.Trim(),
            SoundEffect = string.IsNullOrWhiteSpace(step.SoundEffect) ? "None" : step.SoundEffect.Trim()
        };
    }

    static bool IsValidHexColor(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex) || hex.Length != 7 || hex[0] != '#') return false;
        for (int i = 1; i < 7; i++)
        {
            char c = hex[i];
            if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F')))
                return false;
        }
        return true;
    }

    public static bool IsDueSchedule(ComboSequence seq, DateTime now)
    {
        if (!seq.Enabled || seq.Steps.Count == 0 || string.IsNullOrWhiteSpace(seq.AutoScheduleHHmm))
            return false;
        string today = now.ToString("yyyy-MM-dd");
        if (seq.LastRunYmd == today) return false;
        return seq.AutoScheduleHHmm == now.ToString("HH:mm");
    }
}
