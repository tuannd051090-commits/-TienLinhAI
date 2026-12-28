namespace TienLinh;

public static class AudioSceneMapper
{
    public static string? ResolveAmbienceEvent(
        string? sceneId,
        bool isCultivating,
        bool isNight,
        bool sceneActive)
    {
        if (isNight && isCultivating)
            return "night_cultivation";

        if (sceneActive && !string.IsNullOrWhiteSpace(sceneId))
        {
            return sceneId.Trim().ToLowerInvariant() switch
            {
                "lien-hoa-linh-tri" => "lotus_pond",
                "thanh-van-tien-dao" => "mountain_sanctuary",
                "thien-kiep-linh-son" => "mountain_sanctuary",
                "nguyet-cung-tien-canh" => "celestial_palace",
                "truc-lam-tinh-vien" => "immortal_cave",
                _ => isNight ? "night_cultivation" : "mountain_sanctuary"
            };
        }

        if (isCultivating)
            return "cultivation_loop"; // Resolves via manifest alias to immortal_cave

        return null;
    }

    public static string? ResolveSpellAudioEvent(string? spellOrActionId)
    {
        if (string.IsNullOrWhiteSpace(spellOrActionId)) return null;
        return spellOrActionId.Trim() switch
        {
            "WanJian" => "ten_thousand_swords",
            "ZiXiao" => "heavenly_thunder",
            "FaXiang" => "lotus_shield",
            "BingJing" => "ice_wind",
            "LiuHuo" => "fireball",
            "JinZhong" => "barrier",
            "BeiDou" => "teleport",
            "LianHua" => "spirit_heal",
            "CastHandSeal" => "cultivation_start",
            "SummonSword" => "sword_qi",
            "sword_qi" or "ten_thousand_swords" or "lotus_shield" or "heavenly_thunder" or
            "ice_wind" or "fireball" or "barrier" or "teleport" or "spirit_beast" or "spirit_heal"
                => spellOrActionId.Trim(),
            _ => null
        };
    }
}
