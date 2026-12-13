namespace iCatchReadOnlyViewer.Tests;

public class AuditRegressionTests
{
    [Theory]
    [InlineData(1_699_999_200L, true)]   // 整點
    [InlineData(1_699_999_201L, false)]  // 未對齊
    [InlineData(0L, false)]              // 不合理範圍
    [InlineData(3_000_000_000L, false)]
    public void IsValidIndexHour_RequiresAlignedPlausibleHour(long unix, bool expected)
        => Assert.Equal(expected, MainForm.IsValidIndexHour(unix));

    [Theory]
    [InlineData("2025-01-02_0300_cam01_h264_2560x1920coded_30fps.mp4", true)]
    [InlineData("2025-01-02_0300_cam01_hevc_1920x1080_15fps.mp4", true)]
    [InlineData("2025-01-02_0300_cam99999999999_h264_1x1_1fps.mp4", false)]
    [InlineData("2025-01-02_0300_cam01_h264_99999999999x1_1fps.mp4", false)]
    public void Mp4FullRegex_BoundsDigits(string name, bool ok)
        => Assert.Equal(ok, MainForm.Mp4FullRegex.IsMatch(name));

    [Theory]
    [InlineData("2025-01-02_030512_CAM01_1920x1080.mp4", true)]
    [InlineData("2025-01-02_030512_CAM01_1920x1080_hevc.mp4", true)]
    [InlineData("2025-01-02_036012_CAM01_1920x1080.mp4", false)]  // 分鐘 60
    [InlineData("2025-01-02_030599_CAM01_1920x1080.mp4", false)]  // 秒 99
    [InlineData("2025-01-02_030512_CAM01_99999999999x1.mp4", false)]
    public void Mp4EventRegex_BoundsFields(string name, bool ok)
        => Assert.Equal(ok, MainForm.Mp4EventRegex.IsMatch(name));

    [Fact]
    public void GetSavedSshSecret_ReadsPreloadedEntry_AndReturnsNullWhenMissing()
    {
        var s = new AppSettings();
        string key = AppSettings.NormalizeSshSecretKey("admin@nas:2222");
        s.SavedSshSecrets[key] = SshSecretProtector.Protect("pw-密碼");
        Assert.Equal("pw-密碼", s.GetSavedSshSecret("admin@nas:2222"));
        Assert.Null(s.GetSavedSshSecret("other@nas"));
        Assert.Null(s.GetSavedSshSecret(""));
    }

    [Fact]
    public void GetSavedSshSecret_ConcurrentReads_AreStable()
    {
        var s = new AppSettings();
        s.SavedSshSecrets[AppSettings.NormalizeSshSecretKey("u@h")] = SshSecretProtector.Protect("x");
        Parallel.For(0, 200, _ => Assert.Equal("x", s.GetSavedSshSecret("u@h")));
    }
}
