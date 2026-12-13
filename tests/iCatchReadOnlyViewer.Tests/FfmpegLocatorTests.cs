namespace iCatchReadOnlyViewer.Tests;

public class FfmpegLocatorTests
{
    [Fact]
    public void Resolve_PrefersExistingConfiguredPath()
    {
        string tmp = Path.Combine(Path.GetTempPath(), "ffmpeg-test-" + Guid.NewGuid().ToString("N") + ".exe");
        File.WriteAllText(tmp, "x");
        try
        {
            var (path, source) = FfmpegLocator.Resolve(tmp);
            Assert.Equal(tmp, path);
            Assert.Equal(FfmpegSource.Configured, source);
        }
        finally { File.Delete(tmp); }
    }

    [Fact]
    public void Resolve_IgnoresMissingConfiguredPath()
    {
        var (path, source) = FfmpegLocator.Resolve(@"Z:\definitely\missing\ffmpeg.exe");
        Assert.NotEqual(FfmpegSource.Configured, source);
        Assert.NotEqual(@"Z:\definitely\missing\ffmpeg.exe", path);
    }

    [Fact]
    public async Task Test_ReportsErrorForNonExecutable()
    {
        string tmp = Path.Combine(Path.GetTempPath(), "notexe-" + Guid.NewGuid().ToString("N") + ".exe");
        File.WriteAllText(tmp, "not a program");
        try
        {
            var (line, err) = await FfmpegLocator.TestAsync(tmp);
            Assert.Null(line);
            Assert.False(string.IsNullOrEmpty(err));
        }
        finally { File.Delete(tmp); }
    }
}
