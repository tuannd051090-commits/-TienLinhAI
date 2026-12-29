using System.Text.Json;
using System.Text.Json.Serialization;

namespace TienLinh;

public sealed record SceneEntry(SceneDefinition Definition, string DirectoryPath, string EntryHtmlPath);

public sealed class SceneManager
{
    static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: true) }
    };

    readonly List<SceneEntry> scenes = [];
    public IReadOnlyList<SceneEntry> Scenes => scenes;

    public static string LocateScenesRoot(string? explicitRoot = null)
    {
        if (!string.IsNullOrWhiteSpace(explicitRoot) && Directory.Exists(explicitRoot))
            return Path.GetFullPath(explicitRoot);

        string[] candidates =
        [
            Path.Combine(AppContext.BaseDirectory, "assets", "scenes"),
            Path.Combine(Directory.GetCurrentDirectory(), "assets", "scenes"),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "assets", "scenes"))
        ];

        return candidates.FirstOrDefault(Directory.Exists)
            ?? Path.Combine(AppContext.BaseDirectory, "assets", "scenes");
    }

    public static string? LocateDefaultWallpaperMp4(string? scenesRoot = null)
    {
        string root = LocateScenesRoot(scenesRoot);
        string? assetsDir = Directory.GetParent(root)?.FullName;
        if (assetsDir == null) return null;
        string mp4 = Path.Combine(assetsDir, "wallpapers", "Tieu-Thanh-Y-Dao-Vien-Da-Toa.mp4");
        return File.Exists(mp4) ? mp4 : null;
    }

    public int Reload(string? scenesRoot = null)
    {
        scenes.Clear();
        string root = LocateScenesRoot(scenesRoot);
        if (!Directory.Exists(root)) return 0;

        foreach (string dir in Directory.GetDirectories(root).OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
        {
            string sceneJson = Path.Combine(dir, "scene.json");
            if (!File.Exists(sceneJson)) continue;

            try
            {
                string raw = File.ReadAllText(sceneJson);
                var def = JsonSerializer.Deserialize<SceneDefinition>(raw, JsonOptions);
                if (def == null || string.IsNullOrWhiteSpace(def.Id)) continue;

                string htmlPath = Path.Combine(dir, string.IsNullOrWhiteSpace(def.EntryHtml) ? "index.html" : def.EntryHtml);
                scenes.Add(new SceneEntry(def, dir, htmlPath));
            }
            catch
            {
                // Ignore malformed scene manifests without crashing the app
            }
        }

        return scenes.Count;
    }

    public SceneEntry? Find(string? sceneId)
    {
        if (string.IsNullOrWhiteSpace(sceneId)) return null;
        return scenes.FirstOrDefault(s => string.Equals(s.Definition.Id, sceneId.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    public bool IsUnlocked(SceneDefinition def, int currentRealmIndex) =>
        currentRealmIndex >= def.UnlockRealmIndex;

    public static bool Validate(SceneDefinition def, out List<string> errors)
    {
        errors = [];
        if (string.IsNullOrWhiteSpace(def.Id)) errors.Add("Missing scene id.");
        if (string.IsNullOrWhiteSpace(def.Name)) errors.Add("Missing scene name.");
        if (def.DesignWidth <= 0 || def.DesignHeight <= 0) errors.Add("Invalid design resolution.");
        if (def.Layers.Count == 0) errors.Add("Scene must define at least one layer.");
        if (def.WalkablePolygons.Count == 0) errors.Add("Scene must define at least one walkable polygon.");
        if (def.Spots.Count == 0) errors.Add("Scene must define interactive spots.");

        foreach (var spot in def.Spots)
        {
            if (spot.X is < 0 or > 1 || spot.Y is < 0 or > 1)
                errors.Add($"Spot '{spot.Id}' out of normalized [0..1] range.");
        }

        foreach (var poly in def.WalkablePolygons)
        {
            if (poly.Points.Count < 3)
                errors.Add($"Walkable polygon '{poly.Id}' needs at least 3 points.");
            if (poly.Points.Any(pt => pt.X is < 0 or > 1 || pt.Y is < 0 or > 1))
                errors.Add($"Walkable polygon '{poly.Id}' has out-of-range coordinates.");
        }

        return errors.Count == 0;
    }
}
