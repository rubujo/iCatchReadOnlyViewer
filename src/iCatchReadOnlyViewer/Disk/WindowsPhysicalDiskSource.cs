namespace iCatchReadOnlyViewer;

public sealed record WindowsDriveInfo(string DeviceId, string Model, long SizeBytes, string SerialNumber, string InterfaceType)
{
    public string DisplayLabel =>
        $"{DeviceId} — {SizeBytes / 1073741824.0:F1} GiB — {(string.IsNullOrWhiteSpace(Model) ? Strings.Disk_UnknownModel : Model)}" +
        (string.IsNullOrWhiteSpace(InterfaceType) ? "" : $" [{InterfaceType}]") +
        (string.IsNullOrWhiteSpace(SerialNumber) ? "" : $" SN:{SerialNumber}");
    public override string ToString() => DisplayLabel;
}

public sealed partial class WindowsPhysicalDiskSource : IDiskSource
{
    private const int SectorAlign = 4096;
    private const int LogicalSector = 512;

    [GeneratedRegex(@"^\\\\\.\\PHYSICALDRIVE[0-9]{1,3}$", RegexOptions.IgnoreCase)]
    private static partial Regex PhysicalDrivePattern();

    private readonly string devicePath;
    private readonly string model;
    private readonly long sizeBytes;

    /// <summary>僅接受 PhysicalDriveN 形式的裝置路徑，避免被竄改的設定檔／最近開啟清單開啟任意裝置或路徑。</summary>
    public WindowsPhysicalDiskSource(string devicePath, string model, long sizeBytes)
    {
        if (string.IsNullOrWhiteSpace(devicePath) || !PhysicalDrivePattern().IsMatch(devicePath.Trim()))
            throw new ArgumentException(Loc.F(Strings.Win_InvalidDevicePath, devicePath), nameof(devicePath));
        this.devicePath = devicePath.Trim();
        this.model = model ?? "";
        this.sizeBytes = Math.Max(0, sizeBytes);
    }

    private SafeFileHandle? _handle;
    private bool _disposed;
    private readonly Lock _openLock = new();

    public string DevicePath => devicePath;
    public string Model => model;
    public long SizeBytes => sizeBytes;
    public string DisplayName => string.IsNullOrWhiteSpace(model)
        ? Loc.F(Strings.Win_LocalDiskPath, devicePath)
        : Loc.F(Strings.Win_LocalDiskModelPath, model, devicePath);

    public static bool IsAdministrator()
    {
        using var id = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
    }

    public static async Task<List<WindowsDriveInfo>> ListDrivesAsync(CancellationToken ct)
    {
        string powershell = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");
        var psi = new ProcessStartInfo(powershell, "-NoProfile -NonInteractive -Command \"Get-CimInstance Win32_DiskDrive | Sort-Object Index | Select-Object DeviceID,Model,Size,SerialNumber,InterfaceType | ConvertTo-Json -Compress\"")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8
        };
        using var proc = Process.Start(psi) ?? throw new InvalidOperationException(Strings.Win_PowerShellStartFailed);
        string json, err;
        try
        {
            var outTask = proc.StandardOutput.ReadToEndAsync(ct);
            var errTask = proc.StandardError.ReadToEndAsync(ct);
            await Task.WhenAll(outTask, errTask, proc.WaitForExitAsync(ct));
            json = await outTask;
            err = await errTask;
        }
        catch (OperationCanceledException)
        {
            try { if (!proc.HasExited) proc.Kill(entireProcessTree: true); } catch { }
            throw;
        }
        if (proc.ExitCode != 0)
            throw new IOException(Loc.F(Strings.Win_EnumerateFailed, err.Trim()));

        var list = new List<WindowsDriveInfo>();
        if (string.IsNullOrWhiteSpace(json)) return list;
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind == JsonValueKind.Array)
        {
            foreach (var el in doc.RootElement.EnumerateArray()) AddDrive(el, list);
        }
        else if (doc.RootElement.ValueKind == JsonValueKind.Object)
        {
            AddDrive(doc.RootElement, list);
        }
        return list;

        static void AddDrive(JsonElement el, List<WindowsDriveInfo> target)
        {
            if (el.ValueKind != JsonValueKind.Object) return;
            string dev = el.TryGetProperty("DeviceID", out var d) && d.ValueKind == JsonValueKind.String ? (d.GetString() ?? "").Trim() : "";
            if (string.IsNullOrWhiteSpace(dev)) return;
            string mdl = el.TryGetProperty("Model", out var m) && m.ValueKind == JsonValueKind.String ? (m.GetString() ?? "").Trim() : "";
            long sz = 0;
            if (el.TryGetProperty("Size", out var s))
                sz = s.ValueKind == JsonValueKind.Number && s.TryGetInt64(out long ns) ? ns
                   : s.ValueKind == JsonValueKind.String && long.TryParse(s.GetString(), out long ps) ? ps : 0;
            string sn = el.TryGetProperty("SerialNumber", out var snEl) && snEl.ValueKind == JsonValueKind.String ? (snEl.GetString() ?? "").Trim() : "";
            string iface = el.TryGetProperty("InterfaceType", out var ifEl) && ifEl.ValueKind == JsonValueKind.String ? (ifEl.GetString() ?? "").Trim() : "";
            target.Add(new WindowsDriveInfo(dev, mdl, sz, sn, iface));
        }
    }

    private SafeFileHandle GetHandle()
    {
        lock (_openLock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_handle is { IsInvalid: false, IsClosed: false })
                return _handle;
            try
            {
                _handle = File.OpenHandle(devicePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, FileOptions.RandomAccess);
                return _handle;
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new UnauthorizedAccessException(Loc.F(Strings.Win_AdminRequired, devicePath), ex);
            }
        }
    }

    private int ReadAligned(SafeFileHandle handle, long offset, Span<byte> dest)
    {
        long alignedStart = (offset / SectorAlign) * SectorAlign;
        int headSkip = (int)(offset - alignedStart);
        int alignedLen = ((headSkip + dest.Length + SectorAlign - 1) / SectorAlign) * SectorAlign;
        if (sizeBytes > 0)
        {
            // 不可讀超過磁碟尾端（原始磁碟讀取越界會直接失敗）；尾端以 512 位元組邏輯磁區對齊。
            long remaining = sizeBytes - alignedStart;
            if (remaining <= 0) return 0;
            if (alignedLen > remaining)
                alignedLen = (int)(remaining / LogicalSector * LogicalSector);
            if (alignedLen <= 0) return 0;
        }
        byte[] tmp = System.Buffers.ArrayPool<byte>.Shared.Rent(alignedLen);
        bool addedRef = false;
        try
        {
            handle.DangerousAddRef(ref addedRef);
            int totalRead = 0;
            while (totalRead < alignedLen)
            {
                int n = RandomAccess.Read(handle, tmp.AsSpan(totalRead, alignedLen - totalRead), alignedStart + totalRead);
                if (n == 0) break;
                totalRead += n;
            }
            int avail = Math.Max(0, Math.Min(dest.Length, totalRead - headSkip));
            if (avail > 0)
                tmp.AsSpan(headSkip, avail).CopyTo(dest);
            return avail;
        }
        finally
        {
            if (addedRef) handle.DangerousRelease();
            System.Buffers.ArrayPool<byte>.Shared.Return(tmp);
        }
    }

    public Task<byte[]> ReadIndexAsync(CancellationToken ct) => Task.Run(() =>
    {
        ct.ThrowIfCancellationRequested();
        var handle = GetHandle();
        int len = sizeBytes > 0 ? (int)Math.Min(ICatchParser.DataBase, sizeBytes) : ICatchParser.DataBase;
        var buf = new byte[len];
        int n = ReadAligned(handle, 0, buf);
        return n == len ? buf : buf[..n];
    }, ct);

    public async Task StreamRangeAsync(long start, long stop, Func<byte[], int, Task> onChunk, CancellationToken ct)
    {
        var handle = GetHandle();
        long maxLen = sizeBytes > 0 ? sizeBytes : long.MaxValue;
        long pos = Math.Clamp(start, 0, maxLen);
        long end = Math.Clamp(stop, pos, maxLen);
        var buf = new byte[1024 * 1024];

        while (pos < end)
        {
            ct.ThrowIfCancellationRequested();
            int toRead = (int)Math.Min(buf.Length, end - pos);
            int n = await Task.Run(() => ReadAligned(handle, pos, buf.AsSpan(0, toRead)), ct);
            if (n == 0) break;
            await onChunk(buf, n);
            pos += n;
        }
    }

    public async Task<List<HourEntry>> ScanGapAsync(long startOffset, long stopOffset, Action<int, int> onProgress, CancellationToken ct, bool fullScan = false)
    {
        var ranges = new Dictionary<long, (long MinStart, long MaxEnd)>();
        await Task.Run(() =>
        {
            var handle = GetHandle();
            long maxLen = sizeBytes > 0 ? sizeBytes : throw new InvalidOperationException(Strings.Win_UnknownDiskSize);
            // 全碟掃描從 0 起：索引區後半段也可能存有影像封包（見 README 的 candidates.tsv 說明）。
            long start = Math.Max(fullScan ? 0 : ICatchParser.DataBase, startOffset);
            long stop = stopOffset > 0 ? Math.Min(maxLen, stopOffset) : maxLen;
            long total = Math.Max(1, stop - start);
            const int step = 16 * ICatchParser.MiB;
            var buf = new byte[(fullScan ? 18 : 2) * ICatchParser.MiB];
            int lastPct = -1;

            for (long pos = start; pos < stop; pos += step)
            {
                ct.ThrowIfCancellationRequested();
                int toRead = (int)Math.Min(buf.Length, stop - pos);
                int read = ReadAligned(handle, pos, buf.AsSpan(0, toRead));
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

    public void Dispose()
    {
        lock (_openLock)
        {
            _disposed = true;
            _handle?.Dispose();
            _handle = null;
        }
    }
}
