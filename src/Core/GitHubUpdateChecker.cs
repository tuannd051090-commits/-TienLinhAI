using System.Net;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text.Json;

namespace TienLinh;

public sealed record UpdateCheckResult(
    bool Success,
    bool UpdateAvailable,
    string CurrentVersion,
    string LatestVersion,
    string? ReleaseName,
    string ReleaseUrl,
    string? InstallerDownloadUrl,
    string? ReleaseNotes,
    string? ErrorMessage
);

public static class GitHubUpdateChecker
{
    public const string DefaultOwner = "ntuan25175-source";
    public const string DefaultRepo = "TienLinhAI";

    public static string ReleasesPageUrl(string owner = DefaultOwner, string repo = DefaultRepo) =>
        $"https://github.com/{owner}/{repo}/releases";

    public static Version GetCurrentVersion(Assembly? assembly = null)
    {
        var asm = assembly ?? Assembly.GetEntryAssembly() ?? typeof(GitHubUpdateChecker).Assembly;
        var info = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(info))
        {
            string clean = info.Split('+', 2)[0];
            if (TryParseVersion(clean, out var parsedInfo))
                return parsedInfo;
        }
        var v = asm.GetName().Version;
        return v != null ? NormalizeVersion(v) : new Version(1, 0, 0);
    }

    public static bool TryParseVersion(string? raw, out Version version)
    {
        version = new Version(1, 0, 0);
        if (string.IsNullOrWhiteSpace(raw)) return false;
        string s = raw.Trim().TrimStart('v', 'V');
        int dash = s.IndexOf('-');
        if (dash >= 0) s = s[..dash];
        if (!Version.TryParse(s, out var parsed) || parsed == null)
            return false;
        version = NormalizeVersion(parsed);
        return true;
    }

    static Version NormalizeVersion(Version v) =>
        new(Math.Max(0, v.Major), Math.Max(0, v.Minor), Math.Max(0, v.Build));

    public static UpdateCheckResult ParseReleaseJson(
        string json,
        Version currentVersion,
        string owner = DefaultOwner,
        string repo = DefaultRepo)
    {
        string fallbackUrl = ReleasesPageUrl(owner, repo);
        var cur = NormalizeVersion(currentVersion);
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            string? tag = root.TryGetProperty("tag_name", out var tagEl) ? tagEl.GetString() : null;
            string? name = root.TryGetProperty("name", out var nameEl) ? nameEl.GetString() : null;
            string? htmlUrl = root.TryGetProperty("html_url", out var urlEl) ? urlEl.GetString() : null;
            string? body = root.TryGetProperty("body", out var bodyEl) ? bodyEl.GetString() : null;

            if (!TryParseVersion(tag, out var latest))
            {
                return new UpdateCheckResult(
                    false, false, cur.ToString(3), tag ?? "",
                    name, htmlUrl ?? fallbackUrl, null, body,
                    "Không đọc được số phiên bản từ bản phát hành GitHub.");
            }

            string? exeUrl = null;
            if (root.TryGetProperty("assets", out var assetsEl) && assetsEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var asset in assetsEl.EnumerateArray())
                {
                    string? assetName = asset.TryGetProperty("name", out var an) ? an.GetString() : null;
                    string? dlUrl = asset.TryGetProperty("browser_download_url", out var du) ? du.GetString() : null;
                    if (!string.IsNullOrWhiteSpace(dlUrl) &&
                        !string.IsNullOrWhiteSpace(assetName) &&
                        assetName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        exeUrl = dlUrl;
                        if (assetName.Contains("Setup", StringComparison.OrdinalIgnoreCase))
                            break;
                    }
                }
            }

            bool available = latest > cur;
            return new UpdateCheckResult(
                true,
                available,
                cur.ToString(3),
                latest.ToString(3),
                string.IsNullOrWhiteSpace(name) ? tag : name,
                string.IsNullOrWhiteSpace(htmlUrl) ? fallbackUrl : htmlUrl,
                exeUrl,
                body,
                null);
        }
        catch (Exception ex)
        {
            return new UpdateCheckResult(
                false, false, cur.ToString(3), "",
                null, fallbackUrl, null, null,
                $"Lỗi phân tích dữ liệu GitHub: {ex.Message}");
        }
    }

    public static async Task<UpdateCheckResult> CheckForUpdatesAsync(
        HttpClient? httpClient = null,
        Version? currentVersion = null,
        string owner = DefaultOwner,
        string repo = DefaultRepo,
        CancellationToken ct = default)
    {
        var cur = NormalizeVersion(currentVersion ?? GetCurrentVersion());
        string fallbackUrl = ReleasesPageUrl(owner, repo);
        string apiUrl = $"https://api.github.com/repos/{owner}/{repo}/releases/latest";

        bool ownsClient = httpClient == null;
        var client = httpClient ?? new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, apiUrl);
            req.Headers.UserAgent.Add(new ProductInfoHeaderValue("TienLinhAI", cur.ToString(3)));
            req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));

            using var resp = await client.SendAsync(req, ct).ConfigureAwait(false);
            if (resp.StatusCode == HttpStatusCode.NotFound)
            {
                return new UpdateCheckResult(
                    true, false, cur.ToString(3), cur.ToString(3),
                    null, fallbackUrl, null, null,
                    "Chưa có bản phát hành (Release) nào trên GitHub.");
            }
            if (!resp.IsSuccessStatusCode)
            {
                return new UpdateCheckResult(
                    false, false, cur.ToString(3), "",
                    null, fallbackUrl, null, null,
                    $"GitHub trả về mã {(int)resp.StatusCode} ({resp.ReasonPhrase}).");
            }

            string json = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            return ParseReleaseJson(json, cur, owner, repo);
        }
        catch (OperationCanceledException)
        {
            return new UpdateCheckResult(
                false, false, cur.ToString(3), "",
                null, fallbackUrl, null, null,
                "Hết thời gian kết nối tới GitHub.");
        }
        catch (Exception ex)
        {
            return new UpdateCheckResult(
                false, false, cur.ToString(3), "",
                null, fallbackUrl, null, null,
                $"Không thể kết nối GitHub: {ex.Message}");
        }
        finally
        {
            if (ownsClient) client.Dispose();
        }
    }
}
