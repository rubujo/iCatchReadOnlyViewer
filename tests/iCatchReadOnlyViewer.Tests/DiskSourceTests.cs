namespace iCatchReadOnlyViewer.Tests;

public sealed class ImageDiskSourceTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"icatch-test-{Guid.NewGuid():N}.img");

    public void Dispose() { try { File.Delete(_path); } catch { } }

    private void WriteImage()
    {
        var img = new byte[ICatchParser.DataBase + 2 * ICatchParser.MiB];
        TestData.BuildIndex(TestData.Hour, 0).CopyTo(img, 0);
        TestData.BuildGroup(TestData.Hour, 0, 2, (TestData.Hour + 3) * 1_000_000L).CopyTo(img, ICatchParser.DataBase + 4096);
        File.WriteAllBytes(_path, img);
    }

    [Fact]
    public async Task ReadIndexAsync_ReturnsIndexRegion_AndParses()
    {
        WriteImage();
        using var src = new ImageDiskSource(_path);
        var raw = await src.ReadIndexAsync(CancellationToken.None);
        Assert.Equal(ICatchParser.DataBase, raw.Length);
        Assert.Single(ICatchParser.ParseIndexDetailed(raw).Hours);
    }

    [Fact]
    public async Task StreamRangeAsync_ClampsToFileLength()
    {
        WriteImage();
        using var src = new ImageDiskSource(_path);
        long total = 0;
        await src.StreamRangeAsync(ICatchParser.DataBase, long.MaxValue / 2, (_, n) => { total += n; return Task.CompletedTask; }, CancellationToken.None);
        Assert.Equal(2L * ICatchParser.MiB, total);
    }

    [Fact]
    public async Task ScanGapAsync_FullScan_FindsUnindexedHour()
    {
        WriteImage();
        using var src = new ImageDiskSource(_path);
        var found = await src.ScanGapAsync(ICatchParser.DataBase, 0, (_, _) => { }, CancellationToken.None, fullScan: true);
        Assert.Contains(found, h => h.HourUnix == TestData.Hour && h.DiskPos < 0);
    }

    [Fact]
    public async Task ScanGapAsync_FullScan_FindsPacketsBelowDataBase()
    {
        var img = new byte[ICatchParser.DataBase + 2 * ICatchParser.MiB];
        const int pos = 8 * ICatchParser.MiB;
        TestData.BuildGroup(TestData.Hour, 0, 2, (TestData.Hour + 3) * 1_000_000L).CopyTo(img, pos);
        File.WriteAllBytes(_path, img);
        using var src = new ImageDiskSource(_path);
        var found = await src.ScanGapAsync(0, 0, (_, _) => { }, CancellationToken.None, fullScan: true);
        var hit = Assert.Single(found, h => h.HourUnix == TestData.Hour);
        Assert.Equal(pos, hit.Offset);
    }

    [Fact]
    public async Task StreamRangeAsync_HonoursCancellation()
    {
        WriteImage();
        using var src = new ImageDiskSource(_path);
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            src.StreamRangeAsync(0, 1 << 20, (_, _) => Task.CompletedTask, cts.Token));
    }
}

public class LiveMediaStreamTests
{
    [Fact]
    public void Read_ReturnsEnqueuedBytes_ThenEofAfterFinish()
    {
        using var s = new LiveMediaStream();
        s.Enqueue(42, [1, 2, 3, 4, 5], CancellationToken.None);
        s.Finish();
        var buf = new byte[3];
        Assert.Equal(3, s.Read(buf, 0, 3));
        Assert.Equal(2, s.Read(buf, 0, 3));
        Assert.Equal(0, s.Read(buf, 0, 3));
        Assert.Equal(42, s.LastReadUs);
    }

    [Fact]
    public async Task Dispose_UnblocksPendingRead()
    {
        var s = new LiveMediaStream();
        var read = Task.Run(() => s.Read(new byte[8], 0, 8));
        await Task.Delay(100);
        s.Dispose();
        Assert.Equal(0, await read.WaitAsync(TimeSpan.FromSeconds(5)));
    }
}
