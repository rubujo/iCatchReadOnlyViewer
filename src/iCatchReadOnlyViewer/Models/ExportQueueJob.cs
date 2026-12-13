namespace iCatchReadOnlyViewer;

public enum ExportJobStatus
{
    Waiting,
    Streaming,
    Muxing,
    Completed,
    Failed,
    Cancelled
}

public sealed class ExportQueueJob
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required HourEntry Entry { get; init; }
    public int StartSec { get; init; }
    public int EndSec { get; init; }
    public required string OutputDir { get; set; }
    public bool FastCopy { get; set; }
    public bool IncludeAudio { get; set; } = true;
    public bool IncludeLowFps { get; set; }
    public ExportJobStatus Status { get; set; } = ExportJobStatus.Waiting;
    public string Detail { get; set; } = Strings.Job_Waiting;

    public string RangeText => StartSec == 0 && EndSec >= 3599
        ? Loc.F(Strings.Job_FullHour, Entry.TaipeiTime)
        : $"{Entry.TaipeiTime.AddSeconds(StartSec):yyyy-MM-dd HH:mm:ss} ~ {Entry.TaipeiTime.AddSeconds(EndSec):HH:mm:ss}";

    public string StatusText => Status switch
    {
        ExportJobStatus.Waiting => Strings.Job_Waiting,
        ExportJobStatus.Streaming => Strings.Job_Streaming,
        ExportJobStatus.Muxing => Strings.Job_Muxing,
        ExportJobStatus.Completed => Strings.Job_Completed,
        ExportJobStatus.Failed => Strings.Job_Failed,
        ExportJobStatus.Cancelled => Strings.Job_Cancelled,
        _ => Status.ToString()
    };
}
