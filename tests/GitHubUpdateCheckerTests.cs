using Xunit;

namespace TienLinh.Tests;

public sealed class GitHubUpdateCheckerTests
{
    [Fact]
    public void ReleasesPageUsesNewRepository()
    {
        Assert.Equal("https://github.com/tuannd051090-commits/-TienLinhAI/releases", GitHubUpdateChecker.ReleasesPageUrl());
    }

    [Theory]
    [InlineData("v1.2.3", true, 1, 2, 3)]
    [InlineData("V2.0.1-beta", true, 2, 0, 1)]
    [InlineData("1.0.0", true, 1, 0, 0)]
    [InlineData("", false, 1, 0, 0)]
    [InlineData("invalid", false, 1, 0, 0)]
    public void TryParseVersion_ParsesExpectedVersions(string input, bool expectedOk, int major, int minor, int build)
    {
        bool ok = GitHubUpdateChecker.TryParseVersion(input, out var version);
        Assert.Equal(expectedOk, ok);
        if (expectedOk)
        {
            Assert.Equal(new Version(major, minor, build), version);
        }
    }

    [Fact]
    public void ParseReleaseJson_DetectsNewerVersionAndSetupAsset()
    {
        const string json = """
        {
          "tag_name": "v1.2.0",
          "name": "Tiên Linh AI v1.2.0",
          "html_url": "https://github.com/tuannd051090-commits/-TienLinhAI/releases/tag/v1.2.0",
          "body": "Cập nhật 5 tiên cảnh động",
          "assets": [
            { "name": "SHA256.txt", "browser_download_url": "https://example.com/SHA256.txt" },
            { "name": "TienLinhAI-Setup.exe", "browser_download_url": "https://example.com/TienLinhAI-Setup.exe" }
          ]
        }
        """;

        var result = GitHubUpdateChecker.ParseReleaseJson(json, new Version(1, 0, 0));

        Assert.True(result.Success);
        Assert.True(result.UpdateAvailable);
        Assert.Equal("1.0.0", result.CurrentVersion);
        Assert.Equal("1.2.0", result.LatestVersion);
        Assert.Equal("https://example.com/TienLinhAI-Setup.exe", result.InstallerDownloadUrl);
    }

    [Fact]
    public void ParseReleaseJson_ReportsUpToDateWhenSameOrOlder()
    {
        const string json = """
        {
          "tag_name": "v1.0.0",
          "name": "v1.0.0",
          "html_url": "https://github.com/tuannd051090-commits/-TienLinhAI/releases/tag/v1.0.0",
          "assets": []
        }
        """;

        var result = GitHubUpdateChecker.ParseReleaseJson(json, new Version(1, 0, 0));

        Assert.True(result.Success);
        Assert.False(result.UpdateAvailable);
    }

    [Fact]
    public void ParseReleaseJson_HandlesMalformedJsonSafely()
    {
        var result = GitHubUpdateChecker.ParseReleaseJson("{not-json", new Version(1, 0, 0));
        Assert.False(result.Success);
        Assert.False(result.UpdateAvailable);
        Assert.NotNull(result.ErrorMessage);
    }

    [Fact]
    public void ParseRedirectTagUrl_ExtractsLatestVersionFromReleaseTag()
    {
        var result = GitHubUpdateChecker.ParseRedirectTagUrl(
            "https://github.com/tuannd051090-commits/-TienLinhAI/releases/tag/v1.0.1",
            new Version(1, 0, 0));

        Assert.NotNull(result);
        Assert.True(result!.Success);
        Assert.True(result.UpdateAvailable);
        Assert.Equal("1.0.1", result.LatestVersion);
    }
}
