namespace iCatchReadOnlyViewer;

public sealed class ImageDiskSource(string path) : IDiskSource
{
    public string DisplayName => Loc.F(Strings.Disk_ImageName, Path.GetFileName(path));
    public void Dispose() { }

    public async Task<byte[]> ReadIndexAsync(CancellationToken ct)
    {
        await using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 65536, useAsync: true);
        int len = (int)Math.Min(ICatchParser.DataBase, fs.Length);
        var buf = new byte[len];
        int total = 0;
        while (total < len)
        {
            int n = await fs.ReadAsync(buf.AsMemory(total, len - total), ct);
            if (n == 0) break;
            total += n;
        }
        return total == len ? buf : buf[..total];
    }

    public async Task StreamRangeAsync(long start, long stop, Func<byte[], int, Task> onChunk, CancellationToken ct)
    {
        await using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1048576, useAsync: true);
        long pos = Math.Clamp(start, 0, fs.Length);
        long end = Math.Clamp(stop, pos, fs.Length);
        fs.Seek(pos, SeekOrigin.Begin);

        var buf = new byte[1024 * 1024];
        long rem = end - pos;
        while (rem > 0)
        {
            int toRead = (int)Math.Min(buf.Length, rem);
            int n = await fs.ReadAsync(buf.AsMemory(0, toRead), ct);
            if (n == 0) break;
            await onChunk(buf, n);
            rem -= n;
        }
    }

    public async Task<List<HourEntry>> ScanGapAsync(long startOffset, long stopOffset, Action<int, int> onProgress, CancellationToken ct, bool fullScan = false)
    {
        var ranges = new Dictionary<long, (long MinStart, long MaxEnd)>();
        await Task.Run(async () =>
        {
            await using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 2 * ICatchParser.MiB, useAsync: true);
            // 全碟掃描從 0 起：索引區後半段也可能存有影像封包（見 README 的 candidates.tsv 說明）。
            long start = Math.Max(fullScan ? 0 : ICatchParser.DataBase, startOffset);
            long stop = stopOffset > 0 ? Math.Min(fs.Length, stopOffset) : fs.Length;
            long total = Math.Max(1, stop - start);
            const int step = 16 * ICatchParser.MiB;
            var buf = new byte[(fullScan ? 18 : 2) * ICatchParser.MiB];
            int lastPct = -1;

            for (long pos = start; pos < stop; pos += step)
            {
                ct.ThrowIfCancellationRequested();
                fs.Seek(pos, SeekOrigin.Begin);
                int toRead = (int)Math.Min(buf.Length, stop - pos);
                int read = 0;
                while (read < toRead)
                {
                    int n = await fs.ReadAsync(buf.AsMemory(read, toRead - read), ct);
                    if (n == 0) break;
                    read += n;
                }
                if (fullScan)
                {
                    int owned = Math.Min(step, read);
                    ICatchParser.ScanChunkHours(buf.AsSpan(0, read), pos, owned, ranges);
                }
                else if (ICatchParser.TryReadFirstGroupHour(buf.AsSpan(0, read), out long h) && !ranges.ContainsKey(h))
                {
                    ranges[h] = (pos, pos);
                }
                int pct = (int)((pos - start) * 100 / total);
                if (pct > lastPct)
                {
                    lastPct = pct;
                    onProgress(pct, ranges.Count);
                }
            }
        }, ct);
        return [.. ranges.OrderBy(kv => kv.Key).Select(kv =>
        {
            var dt = DateTimeOffset.FromUnixTimeSeconds(kv.Key).ToOffset(ICatchParser.TaipeiOffset);
            return new HourEntry(kv.Key, dt, kv.Value.MinStart, 0, -1, fullScan ? kv.Value.MaxEnd : null);
        })];
    }
}
