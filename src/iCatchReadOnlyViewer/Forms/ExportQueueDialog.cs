namespace iCatchReadOnlyViewer;

public sealed partial class ExportQueueDialog : Form
{
    private readonly MainForm _owner;
    private readonly AppSettings _settings;

    private readonly Dictionary<Guid, ListViewItem> _rowById = [];
    private bool _selectionUpdateQueued;
    private long _lastDiskRefreshMs;
    private Guid? _lastActiveJobId;

    public ExportQueueDialog(MainForm owner, AppSettings settings)
    {
        _owner = owner;
        _settings = settings;

        InitializeComponent();
        ScaleColumns(1f);

        var selected = _owner.GetSelectedHourEntry();
        if (selected is not null)
        {
            _dtpFrom.Value = selected.TaipeiTime.DateTime;
            _dtpTo.Value = selected.TaipeiTime.DateTime.AddHours(1);
        }
        else
        {
            var hours = _owner.GetIndexHoursSnapshot();
            if (hours.Count > 0)
            {
                _dtpFrom.Value = hours[0].TaipeiTime.DateTime;
                _dtpTo.Value = hours[^1].TaipeiTime.DateTime.AddHours(1);
            }
        }

        if (!string.IsNullOrWhiteSpace(_settings.LastExportDir))
            _txtOutputDir.Text = _settings.LastExportDir;

        _numDiskLimit.Value = Math.Clamp(_settings.MaxDiskUsagePercent, 10, 100);
        _numDiskLimit.ValueChanged += (_, _) =>
        {
            _settings.MaxDiskUsagePercent = (int)_numDiskLimit.Value;
            _settings.Save();
            UpdateDestinationDiskInfo();
        };
        _txtOutputDir.TextChanged += (_, _) => UpdateDestinationDiskInfo();
        UpdateDestinationDiskInfo();

        _btnBrowse.Click += (_, _) => BrowseOutputDir();
        _btnApplyOutDir.Click += (_, _) => ApplyOutputDirToQueue();
        _btnAddRange.Click += (_, _) => AddRangeJobs();
        _btnAddCurrent.Click += (_, _) => AddCurrentHourJob();
        _btnAddAllDetected.Click += (_, _) => AddDetectedHours(unindexedOnly: false);
        _btnAddUnindexedOnly.Click += (_, _) => AddDetectedHours(unindexedOnly: true);
        _btnStart.Click += (_, _) => _owner.StartExportQueue();
        _btnStop.Click += (_, _) => _owner.StopExportQueue();
        _btnRemove.Click += (_, _) => RemoveSelected();
        _btnRetryFailed.Click += (_, _) => RetryFailed();
        _btnClearDone.Click += (_, _) => _owner.ClearCompletedQueueJobs();
        _btnClearAll.Click += (_, _) => _owner.ClearAllNonRunningQueueJobs();
        _btnSaveList.Click += (_, _) => SaveList();
        _btnLoadList.Click += (_, _) => LoadList();
        _listView.SelectedIndexChanged += (_, _) =>
        {
            if (_selectionUpdateQueued) return;
            _selectionUpdateQueued = true;
            BeginInvoke(() =>
            {
                _selectionUpdateQueued = false;
                if (!IsDisposed) UpdateRemoveButtonOnly();
            });
        };

        RefreshQueue();
    }

    private void UpdateDestinationDiskInfo()
    {
        var (summary, isWarn, recPct) = MainForm.InspectDestinationDisk(_txtOutputDir.Text.Trim(), (int)_numDiskLimit.Value);
        // 未指定資料夾時，summary 本身已含建議上限，不再重複附加。
        _lblDiskInfo.Text = string.IsNullOrWhiteSpace(_txtOutputDir.Text)
            ? summary
            : Loc.F(Strings.Export_DiskHintRecommendedAlt, summary, recPct);
        var p = ThemeManager.GetPalette(_settings.ThemeMode);
        _lblDiskInfo.ForeColor = isWarn ? p.WarningFore : p.TextMuted;
    }

    private string? EnsureOutputDir()
    {
        string dir = _txtOutputDir.Text.Trim();
        if (string.IsNullOrWhiteSpace(dir))
        {
            if (!BrowseOutputDir()) return null;
            dir = _txtOutputDir.Text.Trim();
        }
        if (string.IsNullOrWhiteSpace(dir)) return null;
        if (!string.Equals(_settings.LastExportDir, dir, StringComparison.OrdinalIgnoreCase))
        {
            _settings.LastExportDir = dir;
            _settings.Save();
        }
        return dir;
    }

    private bool BrowseOutputDir()
    {
        using var fbd = new FolderBrowserDialog { Description = Strings.Queue_ChooseFolder };
        string current = _txtOutputDir.Text.Trim();
        if (!string.IsNullOrWhiteSpace(current) && Directory.Exists(current))
            fbd.InitialDirectory = current;
        else if (!string.IsNullOrWhiteSpace(_settings.LastExportDir) && Directory.Exists(_settings.LastExportDir))
            fbd.InitialDirectory = _settings.LastExportDir;

        if (fbd.ShowDialog(this) != DialogResult.OK) return false;
        _txtOutputDir.Text = fbd.SelectedPath;
        _settings.LastExportDir = fbd.SelectedPath;
        _settings.Save();
        return true;
    }

    private void AddRangeJobs()
    {
        long fromUnix = new DateTimeOffset(DateTime.SpecifyKind(_dtpFrom.Value, DateTimeKind.Unspecified), ICatchParser.TaipeiOffset).ToUnixTimeSeconds();
        long toUnix = new DateTimeOffset(DateTime.SpecifyKind(_dtpTo.Value, DateTimeKind.Unspecified), ICatchParser.TaipeiOffset).ToUnixTimeSeconds();
        if (toUnix <= fromUnix)
        {
            MessageBox.Show(this, Strings.Export_EndMustBeAfterStart, Strings.Export_RangeError, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        string? outDir = EnsureOutputDir();
        if (outDir is null) return;

        var hours = _owner.GetIndexHoursSnapshot();
        var jobs = new List<ExportQueueJob>();
        foreach (var entry in hours)
        {
            long overlapStart = Math.Max(fromUnix, entry.HourUnix);
            long overlapEndExclusive = Math.Min(toUnix, entry.HourUnix + 3600);
            if (overlapStart >= overlapEndExclusive) continue;

            int startSec = (int)(overlapStart - entry.HourUnix);
            int endSec = (int)(overlapEndExclusive - entry.HourUnix - 1);
            jobs.Add(new ExportQueueJob
            {
                Entry = entry,
                StartSec = startSec,
                EndSec = endSec,
                OutputDir = outDir,
                FastCopy = _chkFastCopy.Checked,
                IncludeAudio = !_chkNoAudio.Checked,
                IncludeLowFps = _chkIncludeLowFps.Checked
            });
        }

        if (jobs.Count == 0)
        {
            MessageBox.Show(this, Strings.Queue_NoHoursInRange, Strings.Queue_NoMatchingTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _owner.AddQueueJobs(jobs);
    }

    private void AddDetectedHours(bool unindexedOnly)
    {
        string? outDir = EnsureOutputDir();
        if (outDir is null) return;

        var (existing, _) = _owner.GetQueueSnapshot();
        var existingHours = existing.Select(j => j.Entry.HourUnix).ToHashSet();
        var hours = _owner.GetIndexHoursSnapshot();
        var jobs = new List<ExportQueueJob>();
        foreach (var entry in hours)
        {
            if (unindexedOnly && entry.DiskPos >= 0) continue;
            if (existingHours.Contains(entry.HourUnix)) continue;
            jobs.Add(new ExportQueueJob
            {
                Entry = entry,
                StartSec = 0,
                EndSec = 3599,
                OutputDir = outDir,
                FastCopy = _chkFastCopy.Checked,
                IncludeAudio = !_chkNoAudio.Checked,
                IncludeLowFps = _chkIncludeLowFps.Checked
            });
        }

        if (jobs.Count == 0)
        {
            MessageBox.Show(this,
                unindexedOnly
                    ? Strings.Queue_NoUnindexedToAdd
                    : Strings.Queue_AllAlreadyQueued,
                Strings.Queue_NothingAddedTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _owner.AddQueueJobs(jobs);
    }

    private void AddCurrentHourJob()
    {
        var entry = _owner.GetSelectedHourEntry();
        if (entry is null)
        {
            MessageBox.Show(this, Strings.Queue_SelectHourFirst, Strings.Queue_NoHourSelectedTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        string? outDir = EnsureOutputDir();
        if (outDir is null) return;

        _owner.AddQueueJobs([
            new ExportQueueJob
            {
                Entry = entry,
                StartSec = 0,
                EndSec = 3599,
                OutputDir = outDir,
                FastCopy = _chkFastCopy.Checked,
                IncludeAudio = !_chkNoAudio.Checked,
                IncludeLowFps = _chkIncludeLowFps.Checked
            }
        ]);
    }

    private void RemoveSelected()
    {
        var ids = new List<Guid>();
        foreach (ListViewItem item in _listView.SelectedItems)
        {
            if (item.Tag is Guid id) ids.Add(id);
        }
        _owner.RemoveSelectedQueueJobs(ids);
    }

    private void RetryFailed()
    {
        var (jobs, isRunning) = _owner.GetQueueSnapshot();
        if (isRunning) return;
        var retryTargets = jobs.Where(j => j.Status is ExportJobStatus.Failed or ExportJobStatus.Cancelled).ToList();
        if (retryTargets.Count == 0) return;

        string? newOutDir = null;
        string currentDir = _txtOutputDir.Text.Trim();
        if (!string.IsNullOrWhiteSpace(currentDir) &&
            retryTargets.Any(j => !string.Equals(j.OutputDir, currentDir, StringComparison.OrdinalIgnoreCase)))
        {
            var ans = MessageBox.Show(this,
                Loc.F(Strings.Queue_RetryPrompt, currentDir),
                Strings.Queue_RetryTitle, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (ans == DialogResult.Cancel) return;
            if (ans == DialogResult.Yes)
            {
                newOutDir = EnsureOutputDir();
                if (newOutDir is null) return;
            }
        }
        _owner.RetryFailedQueueJobs(newOutDir);
    }

    private void ApplyOutputDirToQueue()
    {
        string? outDir = EnsureOutputDir();
        if (outDir is null) return;

        HashSet<Guid>? selectedIds = null;
        if (_listView.SelectedIndices.Count > 0)
        {
            var ans = MessageBox.Show(this,
                Loc.F(Strings.Queue_ApplyScopePrompt, _listView.SelectedIndices.Count, outDir),
                Strings.Queue_ApplyOutDirTitle, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (ans == DialogResult.Cancel) return;
            if (ans == DialogResult.Yes)
            {
                selectedIds = [];
                foreach (int idx in _listView.SelectedIndices)
                {
                    if (_listView.Items[idx].Tag is Guid id) selectedIds.Add(id);
                }
            }
        }

        int updated = _owner.UpdateQueueOutputDir(outDir, selectedIds);
        MessageBox.Show(this,
            updated > 0
                ? Loc.F(Strings.Queue_OutDirUpdated, updated, outDir)
                : Strings.Queue_NothingToUpdate,
            Strings.Queue_ApplyDoneTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private static void ApplyRowVisual(ListViewItem item, ExportQueueJob job, ThemePalette p)
    {
        bool isActive = job.Status is ExportJobStatus.Streaming or ExportJobStatus.Muxing;
        var back = isActive ? p.HourActiveBack : p.InputBack;
        var fore = isActive ? p.HourActiveFore : (job.Status == ExportJobStatus.Failed ? p.WarningFore : p.TextPrimary);
        if (item.BackColor != back) item.BackColor = back;
        if (item.ForeColor != fore) item.ForeColor = fore;
    }

    public void UpdateJobRow(ExportQueueJob job)
    {
        if (IsDisposed || !IsHandleCreated) return;
        if (_rowById.TryGetValue(job.Id, out var item))
        {
            string statusText = job.StatusText;
            if (item.SubItems[1].Text != statusText)
                item.SubItems[1].Text = statusText;
            if (item.SubItems[2].Text != job.Detail)
                item.SubItems[2].Text = job.Detail;
            ApplyRowVisual(item, job, ThemeManager.GetPalette(_settings.ThemeMode));
            if (job.Status is ExportJobStatus.Streaming or ExportJobStatus.Muxing && _lastActiveJobId != job.Id)
            {
                _lastActiveJobId = job.Id;
                item.EnsureVisible();
            }
        }
        long nowMs = Environment.TickCount64;
        if (job.Status is ExportJobStatus.Completed or ExportJobStatus.Failed or ExportJobStatus.Cancelled ||
            nowMs - _lastDiskRefreshMs >= 2000)
        {
            _lastDiskRefreshMs = nowMs;
            UpdateDestinationDiskInfo();
        }
        UpdateSummaryAndButtons();
    }

    private void SaveList()
    {
        var (jobs, _) = _owner.GetQueueSnapshot();
        if (jobs.Count == 0) { MessageBox.Show(this, Strings.Queue_ListEmpty, Strings.Queue_SaveListTitle, MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        using var dlg = new SaveFileDialog
        {
            Title = Strings.Queue_SaveListTitle,
            Filter = Strings.Queue_ListFilter,
            DefaultExt = "json",
            FileName = "export-queue.json",
            OverwritePrompt = true
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            int n = _owner.SaveQueueListToFile(dlg.FileName);
            MessageBox.Show(this, Loc.F(Strings.Queue_ListSaved, n, dlg.FileName), Strings.Queue_SaveListTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, Loc.F(Strings.Queue_ListSaveFailed, ex.Message), Strings.Queue_SaveListTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void LoadList()
    {
        if (_owner.GetIndexSummary().TotalCount == 0)
        {
            MessageBox.Show(this, Strings.Queue_ListNoSource, Strings.Queue_LoadListTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        using var dlg = new OpenFileDialog { Title = Strings.Queue_LoadListTitle, Filter = Strings.Queue_ListFilter, CheckFileExists = true };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            var (added, missing, dup, invalid) = _owner.LoadQueueListFromFile(dlg.FileName);
            MessageBox.Show(this, Loc.F(Strings.Queue_ListLoaded, added, missing, dup, invalid), Strings.Queue_LoadListTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            MessageBox.Show(this, Loc.F(Strings.Queue_ListLoadFailed, ex.Message), Strings.Queue_LoadListTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public void RefreshQueue()
    {
        if (IsDisposed || !IsHandleCreated) return;
        var (jobs, isRunning) = _owner.GetQueueSnapshot();
        var p = ThemeManager.GetPalette(_settings.ThemeMode);

        _listView.BeginUpdate();
        try
        {
            _listView.Items.Clear();
            _rowById.Clear();
            var items = new ListViewItem[jobs.Count];
            for (int i = 0; i < jobs.Count; i++)
            {
                var job = jobs[i];
                var lvi = new ListViewItem(job.RangeText) { Tag = job.Id };
                lvi.SubItems.Add(job.StatusText);
                lvi.SubItems.Add(job.Detail);
                lvi.SubItems.Add(job.OutputDir);
                ApplyRowVisual(lvi, job, p);
                items[i] = lvi;
                _rowById[job.Id] = lvi;
            }
            if (items.Length > 0)
                _listView.Items.AddRange(items);
        }
        finally
        {
            _listView.EndUpdate();
        }

        UpdateDestinationDiskInfo();
        UpdateSummaryAndButtons(jobs, isRunning);
    }

    private void UpdateSummaryAndButtons(List<ExportQueueJob>? jobs = null, bool? isRunning = null)
    {
        if (jobs is null || isRunning is null)
            (jobs, isRunning) = _owner.GetQueueSnapshot();

        int completed = jobs.Count(j => j.Status == ExportJobStatus.Completed);
        var activeJob = jobs.FirstOrDefault(j => j.Status is ExportJobStatus.Streaming or ExportJobStatus.Muxing);
        _lblSummary.Text = activeJob is not null
            ? Loc.F(Strings.Queue_ProgressActive, completed, jobs.Count, activeJob.RangeText, activeJob.StatusText)
            : Loc.F(Strings.Queue_Progress, completed, jobs.Count);
        var (totalHours, hasUnindexed) = _owner.GetIndexSummary();
        _btnAddRange.Enabled = _owner.HasActiveSourceForQueue;
        _btnAddCurrent.Enabled = _owner.HasActiveSourceForQueue && _owner.GetSelectedHourEntry() is not null;
        _btnAddAllDetected.Enabled = _owner.HasActiveSourceForQueue && totalHours > 0;
        _btnAddUnindexedOnly.Enabled = _owner.HasActiveSourceForQueue && hasUnindexed;
        _btnStart.Enabled = !isRunning.Value && _owner.CanStartQueueFromDialog && jobs.Any(j => j.Status == ExportJobStatus.Waiting);
        _btnStop.Enabled = isRunning.Value;
        UpdateRemoveButtonOnly(jobs, isRunning.Value);
        _btnRetryFailed.Enabled = !isRunning.Value && jobs.Any(j => j.Status is ExportJobStatus.Failed or ExportJobStatus.Cancelled);
        _btnApplyOutDir.Enabled = jobs.Any(j => j.Status is ExportJobStatus.Waiting or ExportJobStatus.Failed or ExportJobStatus.Cancelled);
        _btnClearDone.Enabled = jobs.Any(j => j.Status == ExportJobStatus.Completed);
        _btnClearAll.Enabled = jobs.Any(j => j.Status is not ExportJobStatus.Streaming and not ExportJobStatus.Muxing);
    }

    private void UpdateRemoveButtonOnly(List<ExportQueueJob>? jobs = null, bool? isRunning = null)
    {
        int selCount = _listView.SelectedIndices.Count;
        if (selCount == 0)
        {
            _btnRemove.Enabled = false;
            return;
        }
        if (jobs is null || isRunning is null)
            (jobs, isRunning) = _owner.GetQueueSnapshot();
        if (!isRunning.Value)
        {
            _btnRemove.Enabled = true;
            return;
        }
        var activeIds = jobs
            .Where(j => j.Status is ExportJobStatus.Streaming or ExportJobStatus.Muxing)
            .Select(j => j.Id)
            .ToHashSet();
        bool anyRemovable = false;
        foreach (int idx in _listView.SelectedIndices)
        {
            if (_listView.Items[idx].Tag is Guid id && !activeIds.Contains(id))
            {
                anyRemovable = true;
                break;
            }
        }
        _btnRemove.Enabled = anyRemovable;
    }

    private float _colScale = 1f;

    /// <summary>ListView 欄寬不會隨 AutoScale 縮放：以 96 DPI 為基準自行換算。</summary>
    private void ScaleColumns(float _)
    {
        float target = DeviceDpi / 96f;
        float ratio = target / _colScale;
        if (Math.Abs(ratio - 1f) < 0.001f) return;
        foreach (ColumnHeader c in _listView.Columns) c.Width = (int)Math.Round(c.Width * ratio);
        _colScale = target;
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        ScaleColumns(1f);
    }
}
