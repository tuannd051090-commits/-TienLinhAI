using System.Text.Json;

namespace TienLinh;

public sealed record AudioEventEntry(
    string Event,
    string RelativePath,
    AudioCategory Category,
    double DurationSeconds,
    bool Loop,
    double SuggestedVolume,
    string? DisplayNameVi = null);

public sealed class AudioManifest
{
    static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    readonly Dictionary<string, AudioEventEntry> events = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, string> aliases = new(StringComparer.OrdinalIgnoreCase);

    public string RootPath { get; private set; } = "";
    public IReadOnlyDictionary<string, AudioEventEntry> Events => events;
    public IReadOnlyDictionary<string, string> Aliases => aliases;

    public static string LocateAudioRoot(string? explicitRoot = null)
    {
        if (!string.IsNullOrWhiteSpace(explicitRoot) && Directory.Exists(explicitRoot))
            return Path.GetFullPath(explicitRoot);

        string[] candidates =
        [
            Path.Combine(AppContext.BaseDirectory, "assets", "audio"),
            Path.Combine(Directory.GetCurrentDirectory(), "assets", "audio"),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "assets", "audio"))
        ];

        return candidates.FirstOrDefault(Directory.Exists)
            ?? Path.Combine(AppContext.BaseDirectory, "assets", "audio");
    }

    public int Load(string? explicitRoot = null)
    {
        events.Clear();
        aliases.Clear();
        RootPath = LocateAudioRoot(explicitRoot);
        if (!Directory.Exists(RootPath)) return 0;

        LoadManifestFile(Path.Combine(RootPath, "manifest.json"));
        LoadManifestFile(Path.Combine(RootPath, "skills_manifest.json"));
        return events.Count;
    }

    void LoadManifestFile(string path)
    {
        if (!File.Exists(path)) return;
        try
        {
            var doc = JsonSerializer.Deserialize<ManifestDocument>(File.ReadAllText(path), JsonOptions);
            if (doc?.Events != null)
            {
                foreach (var item in doc.Events)
                {
                    if (string.IsNullOrWhiteSpace(item.Event) || string.IsNullOrWhiteSpace(item.File))
                        continue;

                    var category = ResolveCategory(item.File);
                    double vol = item.Suggested_Volume is > 0 and <= 1 ? item.Suggested_Volume : 0.6;
                    events[item.Event.Trim()] = new AudioEventEntry(
                        item.Event.Trim(),
                        item.File.Trim().Replace('/', Path.DirectorySeparatorChar),
                        category,
                        item.Duration_S,
                        item.Loop,
                        vol,
                        item.Name_Vi);
                }
            }

            if (doc?.Aliases != null)
            {
                foreach (var (alias, target) in doc.Aliases)
                {
                    if (!string.IsNullOrWhiteSpace(alias) && !string.IsNullOrWhiteSpace(target))
                        aliases[alias.Trim()] = target.Trim();
                }
            }
        }
        catch
        {
            // Ignore malformed manifest without crashing startup
        }
    }

    static AudioCategory ResolveCategory(string relativePath)
    {
        string norm = relativePath.Replace('\\', '/').TrimStart('/');
        if (norm.StartsWith("ui/", StringComparison.OrdinalIgnoreCase)) return AudioCategory.Ui;
        if (norm.StartsWith("cultivation/", StringComparison.OrdinalIgnoreCase)) return AudioCategory.Cultivation;
        if (norm.StartsWith("spells/", StringComparison.OrdinalIgnoreCase)) return AudioCategory.Skill;
        if (norm.StartsWith("ambience/", StringComparison.OrdinalIgnoreCase)) return AudioCategory.Ambience;
        return AudioCategory.Ui;
    }

    public bool TryGetEvent(string eventName, out AudioEventEntry entry, out string fullPath)
    {
        entry = null!;
        fullPath = "";
        if (string.IsNullOrWhiteSpace(eventName)) return false;

        string key = eventName.Trim();
        if (aliases.TryGetValue(key, out var aliased))
            key = aliased;

        if (!events.TryGetValue(key, out var found))
            return false;

        string path = Path.Combine(RootPath, found.RelativePath);
        if (!File.Exists(path)) return false;

        entry = found;
        fullPath = path;
        return true;
    }

    sealed class ManifestDocument
    {
        public List<ManifestEventDto>? Events { get; set; }
        public Dictionary<string, string>? Aliases { get; set; }
    }

    sealed class ManifestEventDto
    {
        public string Event { get; set; } = "";
        public string File { get; set; } = "";
        public string? Name_Vi { get; set; }
        public double Duration_S { get; set; }
        public bool Loop { get; set; }
        public double Suggested_Volume { get; set; }
    }
}
