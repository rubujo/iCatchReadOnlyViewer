using System.ComponentModel;

namespace iCatchReadOnlyViewer;

// 防止 Visual Studio 將此 partial 檔當成表單開啟設計工具（設計工具只會處理檔案中的第一個型別）。
[DesignerCategory("")]
internal static class MainFormExportQueueDesignerGuard;

// 匯出佇列
public sealed partial class MainForm
{
    private (int StartSec, int EndSec, bool FastCopy, bool IncludeAudio, bool IncludeLowFps)? PromptExportOptions(HourEntry entry)
    {
        using var dlg = new ExportOptionsDialog(entry, _seekBar.Value, _settings);
        if (dlg.ShowDialog(this) != DialogResult.OK) return null;
        return (dlg.StartSec, dlg.EndSec, dlg.FastCopy, dlg.IncludeAudio, dlg.IncludeLowFps);
    }

    internal IReadOnlyList<HourEntry> GetIndexHoursSnapshot() => _index.Values.ToList();
    internal (int TotalCount, bool HasUnindexed) GetIndexSummary() => (_index.Count, _index.Values.Any(e => e.DiskPos < 0));

    internal HourEntry? GetSelectedHourEntry() =>
        _selectedHour is long h && _index.TryGetValue(h, out var entry) ? entry : null;

    internal (List<ExportQueueJob> Jobs, bool IsRunning) GetQueueSnapshot()
    {
        lock (_queueLock)
            return (_exportQueue.ToList(), _isQueueRunning);
    }

    internal void AddQueueJobs(IEnumerable<ExportQueueJob> jobs)
    {
        lock (_queueLock)
            _exportQueue.AddRange(jobs);
        _queueDialog?.RefreshQueue();
    }

    internal void RemoveSelectedQueueJobs(IReadOnlyCollection<Guid> ids)
    {
        if (ids.Count == 0) return;
        var idSet = ids as HashSet<Guid> ?? [.. ids];
        lock (_queueLock)
        {
            _exportQueue.RemoveAll(j =>
                idSet.Contains(j.Id) &&
                j.Status is not ExportJobStatus.Streaming and not ExportJobStatus.Muxing);
        }
        _queueDialog?.RefreshQueue();
    }

    internal void ClearCompletedQueueJobs()
    {
        lock (_queueLock)
            _exportQueue.RemoveAll(j => j.Status == ExportJobStatus.Completed);
        _queueDialog?.RefreshQueue();
    }

    internal int RetryFailedQueueJobs(string? newOutputDir = null)
    {
        int count = 0;
        lock (_queueLock)
        {
            foreach (var j in _exportQueue)
            {
                if (j.Status is ExportJobStatus.Failed or ExportJobStatus.Cancelled)
                {
                    j.Status = ExportJobStatus.Waiting;
                    j.Detail = Strings.Job_Waiting;
                    if (!string.IsNullOrWhiteSpace(newOutputDir))
                        j.OutputDir = newOutputDir;
                    count++;
                }
            }
        }
        _queueDialog?.RefreshQueue();
        return count;
    }

    internal int UpdateQueueOutputDir(string newOutputDir, IReadOnlyCollection<Guid>? selectedIds = null)
    {
        HashSet<Guid>? idSet = selectedIds is { Count: > 0 } ? (selectedIds as HashSet<Guid> ?? [.. selectedIds]) : null;
        int count = 0;
        lock (_queueLock)
        {
            foreach (var j in _exportQueue)
            {
                if (idSet is not null && !idSet.Contains(j.Id)) continue;
                if (j.Status is ExportJobStatus.Waiting or ExportJobStatus.Failed or ExportJobStatus.Cancelled)
                {
                    j.OutputDir = newOutputDir;
                    count++;
                }
            }
        }
        _queueDialog?.RefreshQueue();
        return count;
    }

    internal void ClearAllNonRunningQueueJobs()
    {
        lock (_queueLock)
            _exportQueue.RemoveAll(j => j.Status is not ExportJobStatus.Streaming and not ExportJobStatus.Muxing);
        if (!_isQueueRunning)
            _btnExportQueue.Text = Strings.Queue_ButtonText;
        _queueDialog?.RefreshQueue();
    }

    /// <summary>把目前佇列的工作定義寫入 JSON 清單檔，回傳寫出的工作數。</summary>
    internal int SaveQueueListToFile(string path)
    {
        List<ExportQueueJob> jobs;
        lock (_queueLock) jobs = [.. _exportQueue];
        string tmp = path + ".tmp";
        try
        {
            File.WriteAllText(tmp, QueueListFile.Serialize(jobs));
            File.Move(tmp, path, overwrite: true);
        }
        catch
        {
            try { File.Delete(tmp); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            throw;
        }
        return jobs.Count;
    }

    /// <summary>
    /// 從 JSON 清單檔載入工作：只加入目前索引內存在的小時，並略過與佇列內相同的工作。
    /// 格式錯誤會丟 <see cref="InvalidDataException"/>。
    /// </summary>
    internal (int Added, int MissingHour, int Duplicate, int Invalid) LoadQueueListFromFile(string path)
    {
        if (new FileInfo(path).Length > QueueListFile.MaxFileBytes)
            throw new InvalidDataException("List file is too large.");
        var (listed, invalid) = QueueListFile.Parse(File.ReadAllText(path));
        int added = 0, missing = 0, dup = 0;
        lock (_queueLock)
        {
            foreach (var j in listed)
            {
                if (!_index.TryGetValue(j.HourUnix, out var entry)) { missing++; continue; }
                bool exists = _exportQueue.Any(q =>
                    q.Status is ExportJobStatus.Waiting or ExportJobStatus.Streaming or ExportJobStatus.Muxing &&
                    q.Entry.HourUnix == j.HourUnix && q.StartSec == j.StartSec && q.EndSec == j.EndSec &&
                    string.Equals(q.OutputDir, j.OutputDir, StringComparison.OrdinalIgnoreCase) &&
                    q.FastCopy == j.FastCopy && q.IncludeAudio == j.IncludeAudio && q.IncludeLowFps == j.IncludeLowFps);
                if (exists) { dup++; continue; }
                _exportQueue.Add(new ExportQueueJob
                {
                    Entry = entry,
                    StartSec = j.StartSec,
                    EndSec = j.EndSec,
                    OutputDir = j.OutputDir,
                    FastCopy = j.FastCopy,
                    IncludeAudio = j.IncludeAudio,
                    IncludeLowFps = j.IncludeLowFps
                });
                added++;
            }
        }
        _queueDialog?.RefreshQueue();
        return (added, missing, dup, invalid);
    }

    private void ClearExportQueue()
    {
        lock (_queueLock)
            _exportQueue.Clear();
        _btnExportQueue.Text = Strings.Queue_ButtonText;
        _queueDialog?.RefreshQueue();
    }

    private void OpenOrFocusExportQueueDialog()
    {
        if (_source is null || _index.Count == 0) return;
        if (_queueDialog is not null && !_queueDialog.IsDisposed)
        {
            if (_queueDialog.WindowState == FormWindowState.Minimized)
                _queueDialog.WindowState = FormWindowState.Normal;
            _queueDialog.BringToFront();
            _queueDialog.Activate();
            return;
        }

        _queueDialog = new ExportQueueDialog(this, _settings);
        _queueDialog.FormClosed += (_, _) => _queueDialog = null;
        ThemeManager.ApplyTheme(_queueDialog, _settings.ThemeMode);
        _queueDialog.Show(this);
    }

    internal void StartExportQueue()
    {
        if (IsBusyIo || _isClosing || IsDisposed || _source is null) return;
        int waitingCount;
        lock (_queueLock)
            waitingCount = _exportQueue.Count(j => j.Status == ExportJobStatus.Waiting);
        if (waitingCount == 0)
        {
            MessageBox.Show(this, Strings.Queue_NoWaitingJobs, Strings.Queue_Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        string? ffmpeg = EnsureFfmpegPath();
        if (ffmpeg is null) return;

        _queueCts?.Dispose();
        _queueCts = new CancellationTokenSource();
        _isQueueRunning = true;
        RefreshControlStates();
        _queueRunnerTask = RunExportQueueAsync(_source, ffmpeg, _queueCts.Token);
    }

    internal void StopExportQueue()
    {
        _queueCts?.Cancel();
    }

    private async Task CancelAndWaitQueueAsync()
    {
        _queueCts?.Cancel();
        if (_queueRunnerTask is not null)
        {
            try { await _queueRunnerTask; }
            catch { }
        }
        _queueCts?.Dispose();
        _queueCts = null;
        _queueRunnerTask = null;
        _isQueueRunning = false;
    }

    private async Task RunExportQueueAsync(IDiskSource source, string ffmpeg, CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                ExportQueueJob? job;
                int total;
                int completedOrActive;
                lock (_queueLock)
                {
                    job = _exportQueue.FirstOrDefault(j => j.Status == ExportJobStatus.Waiting);
                    total = _exportQueue.Count;
                    completedOrActive = _exportQueue.Count(j => j.Status != ExportJobStatus.Waiting) + (job is not null ? 1 : 0);
                    if (job is not null)
                    {
                        job.Status = ExportJobStatus.Streaming;
                        job.Detail = Strings.Queue_PreparingStream;
                    }
                }
                if (job is null) break;

                SafeBeginInvoke(() =>
                {
                    _btnExportQueue.Text = Loc.F(Strings.Queue_ButtonProgress, completedOrActive, total);
                    _lblStatus.Text = Loc.F(Strings.Queue_StatusProgress, completedOrActive, total, job.RangeText);
                    _queueDialog?.RefreshQueue();
                });

                try
                {
                    var (exported, audioCount, skippedSegs) = await ExportHourRangeCoreAsync(
                        source,
                        job.Entry,
                        job.StartSec,
                        job.EndSec,
                        job.OutputDir,
                        ffmpeg,
                        detail =>
                        {
                            lock (_queueLock) job.Detail = detail;
                            SafeBeginInvoke(() => _queueDialog?.UpdateJobRow(job));
                        },
                        ct,
                        job.FastCopy,
                        status =>
                        {
                            lock (_queueLock) job.Status = status;
                            SafeBeginInvoke(() => _queueDialog?.UpdateJobRow(job));
                        },
                        includeAudio: job.IncludeAudio,
                        includeLowFps: job.IncludeLowFps);

                    lock (_queueLock)
                    {
                        job.Status = ExportJobStatus.Completed;
                        job.Detail = Loc.F(Strings.Queue_JobDone, exported, audioCount)
                            + FormatSkipped(skippedSegs);
                    }
                }
                catch (OperationCanceledException)
                {
                    lock (_queueLock)
                    {
                        job.Status = ExportJobStatus.Cancelled;
                        job.Detail = Strings.Job_Cancelled;
                    }
                    SafeBeginInvoke(() => _queueDialog?.UpdateJobRow(job));
                    break;
                }
                catch (DiskSpaceLimitException ex)
                {
                    lock (_queueLock)
                    {
                        job.Status = ExportJobStatus.Failed;
                        job.Detail = ex.Message;
                    }
                    SafeBeginInvoke(() => _queueDialog?.UpdateJobRow(job));
                    SafeBeginInvoke(() =>
                    {
                        _lblStatus.Text = ex.Message;
                        MessageBox.Show(this, ex.Message, Strings.Queue_DiskFullTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    });
                    break;
                }
                catch (Exception ex)
                {
                    lock (_queueLock)
                    {
                        job.Status = ExportJobStatus.Failed;
                        job.Detail = ex.Message;
                    }
                }

                SafeBeginInvoke(() => _queueDialog?.UpdateJobRow(job));
            }
        }
        finally
        {
            _isQueueRunning = false;
            SafeBeginInvoke(() =>
            {
                _btnExportQueue.Text = Strings.Queue_ButtonText;
                _lblStatus.Text = ct.IsCancellationRequested ? Strings.Queue_Stopped : Strings.Queue_Finished;
                RefreshControlStates();
            });
        }
    }
}
