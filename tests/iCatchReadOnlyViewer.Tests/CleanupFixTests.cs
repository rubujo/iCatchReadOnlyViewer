namespace iCatchReadOnlyViewer.Tests;

/// <summary>匯出檔名不覆蓋既有檔案、佇列檔路徑需為完整路徑。</summary>
public class UniqueOutputPathTests : IDisposable
{
    private readonly string _dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"uop-{Guid.NewGuid():N}")).FullName;
    public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

    [Fact]
    public void FreeName_IsUsedAsIs()
    {
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Assert.Equal(Path.Combine(_dir, "a.mp4"), MainForm.UniqueOutputPath(_dir, "a", "h264", used));
    }

    [Fact]
    public void ExistingFile_IsNeverOverwritten_AndKeepsContent()
    {
        string a = Path.Combine(_dir, "a.mp4");
        File.WriteAllText(a, "original");
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string p1 = MainForm.UniqueOutputPath(_dir, "a", "h264", used);
        Assert.Equal(Path.Combine(_dir, "a_h264.mp4"), p1);
        File.WriteAllText(p1, "x");
        string p2 = MainForm.UniqueOutputPath(_dir, "a", "h264", new HashSet<string>(StringComparer.OrdinalIgnoreCase));
        Assert.Equal(Path.Combine(_dir, "a_h264_2.mp4"), p2);
        Assert.Equal("original", File.ReadAllText(a));
    }

    [Fact]
    public void WithoutCodecSuffix_NumbersDirectly()
    {
        File.WriteAllText(Path.Combine(_dir, "a.mp4"), "x");
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Assert.Equal(Path.Combine(_dir, "a_2.mp4"), MainForm.UniqueOutputPath(_dir, "a", null, used));
    }

    [Fact]
    public void SameBatchNames_DoNotCollide_CaseInsensitive()
    {
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string p1 = MainForm.UniqueOutputPath(_dir, "A", "hevc", used);
        string p2 = MainForm.UniqueOutputPath(_dir, "a", "hevc", used);
        string p3 = MainForm.UniqueOutputPath(_dir, "a", "hevc", used);
        Assert.Equal(3, new[] { p1, p2, p3 }.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }
}

public class QueueListPathTests
{
    private static string Json(string dir) =>
        "{\"Format\":\"icatch-export-queue\",\"Version\":1,\"Jobs\":[{\"HourUnix\":" + TestData.Hour +
        ",\"StartSec\":0,\"EndSec\":59,\"OutputDir\":" + System.Text.Json.JsonSerializer.Serialize(dir) +
        ",\"FastCopy\":false,\"IncludeAudio\":true,\"IncludeLowFps\":false}]}";

    [Theory]
    [InlineData(@"C:out")]          // 磁碟機相對路徑
    [InlineData(@"\out")]           // 無磁碟機的根相對路徑
    [InlineData(@"out\sub")]        // 相對路徑
    public void NotFullyQualified_IsRejected(string dir)
    {
        var (jobs, invalid) = QueueListFile.Parse(Json(dir));
        Assert.Empty(jobs);
        Assert.Equal(1, invalid);
    }

    [Theory]
    [InlineData(@"C:\out")]
    [InlineData(@"\\server\share\out")]
    public void FullyQualified_IsAccepted(string dir)
    {
        var (jobs, invalid) = QueueListFile.Parse(Json(dir));
        Assert.Single(jobs);
        Assert.Equal(0, invalid);
    }
}
