namespace iCatchReadOnlyViewer;

// -----------------------------------------------------------------------------
// Raw Disk Source Abstraction (SSH Read-Only or Local .img)
// -----------------------------------------------------------------------------
public interface IDiskSource : IDisposable
{
    string DisplayName { get; }
    Task<byte[]> ReadIndexAsync(CancellationToken ct);
    Task StreamRangeAsync(long start, long stop, Func<byte[], int, Task> onChunk, CancellationToken ct);
    Task<List<HourEntry>> ScanGapAsync(long startOffset, long stopOffset, Action<int, int> onProgress, CancellationToken ct, bool fullScan = false);
}

public sealed record RemoteDiskInfo(string DevicePath, long SizeBytes, bool IsReadOnly, string Model, string Serial)
{
    public string DisplayLabel =>
        $"{DevicePath} — {SizeBytes / 1073741824.0:F1} GiB — {(string.IsNullOrWhiteSpace(Model) ? Strings.Disk_UnknownModel : Model)}" +
        (string.IsNullOrWhiteSpace(Serial) ? "" : $" [SN:{Serial}]") +
        (IsReadOnly ? Strings.Disk_ReadOnlySuffix : Strings.Disk_NotReadOnlySuffix);
    public override string ToString() => DisplayLabel;
}
