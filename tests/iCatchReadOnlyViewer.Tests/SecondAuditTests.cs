using System.Text.Json;
using iCatchReadOnlyViewer.Resources;

namespace iCatchReadOnlyViewer.Tests;

/// <summary>第二輪審計修正的回歸測試（不呼叫會寫入真實 settings.json 的方法）。</summary>
public class SecondAuditTests
{
    [Fact]
    public void Sanitize_ReplacesNullCollections_AndRestoresCaseInsensitiveDictionaries()
    {
        const string json = """
            {
              "RecentSources": null,
              "SshProfiles": null,
              "SavedSshSecrets": { "Root@Host:22": "abc" },
              "KnownHostFingerprints": null,
              "Language": "fr",
              "ThemeMode": null
            }
            """;
        var s = JsonSerializer.Deserialize<AppSettings>(json)!.Sanitize();

        Assert.NotNull(s.RecentSources);
        Assert.NotNull(s.SshProfiles);
        Assert.NotNull(s.KnownHostFingerprints);
        Assert.Equal(Loc.AutoLanguage, s.Language);   // 不支援的語言退回 auto
        Assert.Equal("system", s.ThemeMode);
        Assert.True(s.SavedSshSecrets.ContainsKey("root@host:22")); // 比較器為不分大小寫
    }

    [Theory]
    [InlineData("@host", "host", 22, "root")]
    [InlineData("  @host:2200", "host", 2200, "root")]
    [InlineData("admin@10.0.0.5", "10.0.0.5", 22, "admin")]
    public void ParseTarget_EmptyUserFallsBackToRoot(string raw, string host, int port, string user)
    {
        var (h, p, u) = SshDiskSource.ParseTarget(raw);
        Assert.Equal((host, port, user), (h, p, u));
    }

    [Fact]
    public void TryReadFirstGroupHour_AcceptsPlausibleTimestamp()
    {
        var data = TestData.BuildGroup(TestData.Hour, camera: 0, channel: 2, us: TestData.Hour * 1_000_000L + 1);
        Assert.True(ICatchParser.TryReadFirstGroupHour(data, out long h));
        Assert.Equal(TestData.Hour, h);
    }

    [Fact]
    public void TryReadFirstGroupHour_RejectsImplausibleTimestamp()
    {
        // 時間戳 ≈ 3610（1970 年）：隨機位元組誤判的典型情況，不應被當成有效小時。
        var data = TestData.BuildGroup(3600, camera: 0, channel: 2, us: 3_600_000_000L);
        Assert.False(ICatchParser.TryReadFirstGroupHour(data, out _));
    }

    [Theory]
    [InlineData("2025-01-02_030512_CAM01_1920x1080_h264_2.mp4", true)]  // 匯出時的檔名衝突後綴
    [InlineData("2025-01-02_030512_CAM01_1920x1080_2.mp4", true)]
    [InlineData("2025-01-02_030512_CAM01_1920x1080_abc.mp4", false)]
    public void Mp4EventRegex_AcceptsCollisionSuffix(string name, bool ok)
        => Assert.Equal(ok, MainForm.Mp4EventRegex.IsMatch(name));
}
