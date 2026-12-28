namespace TienLinh;

public enum AudioCategory
{
    Ui,
    Cultivation,
    Skill,
    Ambience
}

public sealed class AudioOptions
{
    public bool Enabled { get; set; } = true;
    public double MasterVolume { get; set; } = 0.85;
    public double AmbienceVolume { get; set; } = 0.45;
    public double UiVolume { get; set; } = 0.65;
    public double CultivationVolume { get; set; } = 0.70;
    public double SkillVolume { get; set; } = 0.75;
    public bool AmbienceEnabled { get; set; } = true;
    public bool UiEnabled { get; set; } = true;
    public bool CultivationEnabled { get; set; } = true;
    public bool SkillEnabled { get; set; } = true;

    public static double Clamp01(double value) =>
        double.IsNaN(value) ? 0 : Math.Clamp(value, 0, 1);

    public bool IsCategoryEnabled(AudioCategory category) => Enabled && category switch
    {
        AudioCategory.Ui => UiEnabled,
        AudioCategory.Cultivation => CultivationEnabled,
        AudioCategory.Skill => SkillEnabled,
        AudioCategory.Ambience => AmbienceEnabled,
        _ => true
    };

    public double CategoryVolume(AudioCategory category) => Clamp01(category switch
    {
        AudioCategory.Ui => UiVolume,
        AudioCategory.Cultivation => CultivationVolume,
        AudioCategory.Skill => SkillVolume,
        AudioCategory.Ambience => AmbienceVolume,
        _ => 1.0
    });

    public double EffectiveVolume(AudioCategory category, double suggestedVolume = 1.0)
    {
        if (!IsCategoryEnabled(category)) return 0;
        return Clamp01(MasterVolume) * CategoryVolume(category) * Clamp01(suggestedVolume);
    }
}
