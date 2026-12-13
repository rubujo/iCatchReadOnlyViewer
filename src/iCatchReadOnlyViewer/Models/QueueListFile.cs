using System.Text.Json;

namespace iCatchReadOnlyViewer;

/// <summary>匯出佇列清單檔（JSON）中的單一工作定義；只保存「要匯出什麼」，不含執行狀態。</summary>
public sealed record QueueListJob(
    long HourUnix,
    int StartSec,
    int EndSec,
    string OutputDir,
    bool FastCopy,
    bool IncludeAudio,
    bool IncludeLowFps);

/// <summary>匯出佇列清單檔的讀寫與驗證（純資料，不碰 UI 與磁碟來源）。</summary>
public static class QueueListFile
{
    public const string FormatId = "icatch-export-queue";
    public const int CurrentVersion = 1;
    public const long MaxFileBytes = 8L * 1024 * 1024;
    public const int MaxJobs = 10_000;

    private sealed class FileModel
    {
        public string Format { get; set; } = "";
        public int Version { get; set; }
        public List<QueueListJob?> Jobs { get; set; } = [];
    }

    private static readonly JsonSerializerOptions s_options = new() { WriteIndented = true };

    public static string Serialize(IEnumerable<ExportQueueJob> jobs)
    {
        var model = new FileModel
        {
            Format = FormatId,
            Version = CurrentVersion,
            Jobs = [.. jobs.Select(j => (QueueListJob?)new QueueListJob(
                j.Entry.HourUnix, j.StartSec, j.EndSec, j.OutputDir, j.FastCopy, j.IncludeAudio, j.IncludeLowFps))]
        };
        return JsonSerializer.Serialize(model, s_options);
    }

    /// <summary>解析並驗證清單檔。格式不符丟 <see cref="InvalidDataException"/>；個別無效的工作會被略過並計入 Invalid。</summary>
    public static (List<QueueListJob> Jobs, int Invalid) Parse(string json)
    {
        FileModel? model;
        try { model = JsonSerializer.Deserialize<FileModel>(json); }
        catch (JsonException ex) { throw new InvalidDataException(ex.Message, ex); }

        if (model is null || !string.Equals(model.Format, FormatId, StringComparison.Ordinal) ||
            model.Version < 1 || model.Version > CurrentVersion || model.Jobs is null)
            throw new InvalidDataException("Not an export queue list file.");

        if (model.Jobs.Count > MaxJobs) throw new InvalidDataException("Too many jobs.");
        var result = new List<QueueListJob>();
        int invalid = 0;
        foreach (var j in model.Jobs)
        {
            if (j is null || !IsValid(j)) { invalid++; continue; }
            result.Add(j with { OutputDir = j.OutputDir.Trim() });
        }
        return (result, invalid);
    }

    private static bool IsValid(QueueListJob j)
    {
        if (!MainForm.IsValidIndexHour(j.HourUnix)) return false;
        if (j.StartSec < 0 || j.EndSec > 3599 || j.StartSec > j.EndSec) return false;
        if (string.IsNullOrWhiteSpace(j.OutputDir)) return false;
        string dir = j.OutputDir.Trim();
        if (dir.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || !Path.IsPathFullyQualified(dir)) return false;
        try { _ = Path.GetFullPath(dir); }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException) { return false; }
        return true;
    }
}
