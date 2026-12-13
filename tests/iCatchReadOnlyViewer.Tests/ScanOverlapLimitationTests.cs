namespace iCatchReadOnlyViewer.Tests;

/// <summary>
/// 記錄全碟掃描（16 MiB 步進、18 MiB 緩衝區）目前的已知限制：起點在擁有區、但結尾超出緩衝區的群組不會被收錄。
/// 這些測試描述「現況行為」；若日後放大重疊視窗，A 應改為斷言「找得到」。
/// </summary>
public class ScanOverlapLimitationTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"ovl-{Guid.NewGuid():N}.img");
    public void Dispose() { try { File.Delete(_path); } catch { } }
    private const int M = ICatchParser.MiB;

    private async Task<List<HourEntry>> Scan(params (long hour, long pos, int payload)[] groups)
    {
        var img = new byte[40 * M];
        foreach (var (hour, pos, payload) in groups)
            TestData.BuildGroup(hour, 0, 2, (hour + 3) * 1_000_000L, payloadLen: payload).CopyTo(img, pos);
        File.WriteAllBytes(_path, img);
        using var src = new ImageDiskSource(_path);
        return await src.ScanGapAsync(0, 0, (_, _) => { }, CancellationToken.None, fullScan: true);
    }

    [Fact]
    public async Task BigGroupCrossingBufferEnd_OnlyGroupOfHour_IsMissed() =>
        Assert.DoesNotContain(await Scan((TestData.Hour, 15 * M + M / 2, 4 * M)), h => h.HourUnix == TestData.Hour);

    [Fact]
    public async Task SmallGroupNear16MiB_IsFound() =>
        Assert.Contains(await Scan((TestData.Hour, 15 * M + 9 * M / 10, M + M / 2)), h => h.HourUnix == TestData.Hour);

    [Fact]
    public async Task GroupEndingInsideBuffer_IsFound() =>
        Assert.Contains(await Scan((TestData.Hour, 14 * M, 3 * M)), h => h.HourUnix == TestData.Hour);

    [Fact]
    public async Task MissedGroup_OnlyShrinksRange_WhenHourHasOtherGroups()
    {
        var found = await Scan(
            (TestData.Hour, 1 * M, 100_000),
            (TestData.Hour, 15 * M + M / 2, 4 * M),   // 會被漏掉
            (TestData.Hour, 30 * M, 100_000));
        var h = Assert.Single(found, x => x.HourUnix == TestData.Hour);
        Assert.Equal(1 * M, h.Offset);
        Assert.True(h.EndOffset > 30 * M);
    }
}
