namespace TienLinh;

public sealed class SceneAssetManager
{
    public const long MaxSingleAssetBytes = 50L * 1024 * 1024;
    readonly HashSet<string> activeSceneIds = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyCollection<string> ActiveSceneIds => activeSceneIds;

    public void MarkActive(string sceneId)
    {
        if (string.IsNullOrWhiteSpace(sceneId)) return;
        activeSceneIds.Clear();
        activeSceneIds.Add(sceneId);
    }

    public void ReleaseAll()
    {
        activeSceneIds.Clear();
        GC.Collect(1, GCCollectionMode.Optimized, blocking: false);
    }

    public static bool ValidateAssetDirectory(string directoryPath, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(directoryPath) || !Directory.Exists(directoryPath))
        {
            error = "Thư mục tài nguyên không tồn tại.";
            return false;
        }

        foreach (string file in Directory.GetFiles(directoryPath, "*", SearchOption.AllDirectories))
        {
            var info = new FileInfo(file);
            if (info.Length > MaxSingleAssetBytes)
            {
                error = $"Tệp '{info.Name}' vượt quá giới hạn 50 MB.";
                return false;
            }
        }
        return true;
    }
}
