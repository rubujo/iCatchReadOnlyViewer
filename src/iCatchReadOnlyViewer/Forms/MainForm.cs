namespace iCatchReadOnlyViewer;

// -----------------------------------------------------------------------------
// WinForms UI
// -----------------------------------------------------------------------------
public sealed partial class MainForm : Form
{
    private readonly LibVLC _libVlc;
    private readonly AppSettings _settings = AppSettings.Load();
    private bool _suppressDtpSync;
    private int _hourMinSec;
    private int _hourMaxSec = -1;
    private bool _hasStartedPlaying;
    private Button[] _calDays = [];
    private Label[] _weekdayLabels = [];
    private DateTime _calMonth = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private DateTime? _selectedDay;

    private IDiskSource? _source;
    private SortedDictionary<long, HourEntry> _index = new();
    private Dictionary<DateTime, List<HourEntry>> _byDay = [with(capacity: 600)];
    private long? _selectedHour;
    private int? _zoomedCam;
    private CancellationTokenSource? _streamCts;
    private Task? _streamConsumerTask;
    private Task? _streamDownloadTask;
    private int _streamGeneration;
    private CancellationTokenSource? _scanCts;
    private Task? _scanTask;
    private long? _cachedHourUnix;
    private List<VideoPacket> _cachedPackets = [];
    private List<AudioPacket> _cachedAudioPackets = [];
    private bool _cachedComplete;
    private int _playStartSecond;
    private double _playPositionSec;
    private long _lastClockTickMs;
    private static readonly float[] PlaybackRates = [0.5f, 1.0f, 2.0f, 4.0f, 8.0f, 16.0f, 32.0f];
    private static bool IsTrickPlayRate(float rate) => rate >= 8.0f;

    private float _playbackRate = 1.0f;
    private volatile float _activePlayRate = 1.0f;
    private int _paceResetRequested;
    private readonly ConcurrentDictionary<int, double> _estimatedKfRates = new();
    private volatile bool _soloZoomEnabled;
    private volatile int _soloZoomCam;
    private volatile int _streamPolicyIndex;
    private bool _isPaused;
    private bool _isDraggingSeek;
    private Microsoft.Win32.UserPreferenceChangedEventHandler? _userPrefHandler;
    private bool _hasLoadedSource;

    private sealed record AudioOption(int? Cam, string Label)
    {
        public override string ToString() => Label;
    }

    private sealed record StreamProfile(VideoCodec Codec, int Width, int Height, int Fps)
    {
        public long PixelArea => (long)Width * Height;
        public string Label => $"{Codec.ToString().ToUpperInvariant()} {Width}x{Height}@{Fps}fps";
        public override string ToString() => Label;
    }

    private sealed record HourEventSegment(int Camera, VideoCodec Codec, int Width, int Height, int Fps, long StartUs, long EndUs, int StartSec, int Frames)
    {
        public override string ToString()
        {
            var startLocal = DateTimeOffset.FromUnixTimeSeconds(StartUs / 1_000_000L).ToOffset(ICatchParser.TaipeiOffset);
            double durSec = Math.Max(0, (EndUs - StartUs) / 1_000_000.0);
            return durSec > 0
                ? $"CAM {Camera:D2} {startLocal:HH:mm:ss} ({durSec:F0}s, {Width}x{Height}@{Fps})"
                : Loc.F(Strings.Seg_EventLabel, Camera, startLocal, Width, Height);
        }
    }

    private sealed record Mp4FileEntry(string FullPath, long HourUnix, int Camera, VideoCodec Codec, int Width, int Height, int Fps, bool IsFull, bool IsEvent, int OffsetSec)
    {
        public long PixelArea => (long)Width * Height;
        public override string ToString()
        {
            if (IsEvent)
            {
                var dt = DateTimeOffset.FromUnixTimeSeconds(HourUnix + OffsetSec).ToOffset(ICatchParser.TaipeiOffset);
                return Loc.F(Strings.Seg_EventDetail, dt, Width, Height, Codec.ToString().ToUpperInvariant());
            }
            return Loc.F(Strings.Seg_ProfileLabel, Codec.ToString().ToUpperInvariant(), Width, Height, Fps, IsFull ? Strings.Seg_Full : Strings.Seg_Fragment);
        }
    }

    private string? _mp4RootDir;
    private Dictionary<long, List<Mp4FileEntry>> _mp4HourFiles = [];
    private Dictionary<int, Mp4FileEntry> _mp4ActiveFiles = [];
    private bool IsMp4FolderMode => !string.IsNullOrWhiteSpace(_mp4RootDir);

    private sealed class CameraTile
    {
        public required int Camera { get; init; }
        public required CameraTileControl Container { get; init; }
        public required Control Header { get; init; }
        public required Label Title { get; init; }
        public required ComboBox ProfileSelector { get; init; }
        public required Button ZoomButton { get; init; }
        public required Label EmptyLabel { get; init; }
        public required VideoView View { get; init; }
        public required MediaPlayer Player { get; init; }
        public LiveMediaStream? Stream { get; set; }
        public CancellationTokenSource? ReplayCts { get; set; }
        public Task? ReplayTask { get; set; }
        public SemaphoreSlim ReplayGate { get; } = new(1, 1);
        public int ReplayGeneration;
        public Lock StreamLock { get; } = new();
        public StreamMediaInput? Input { get; set; }
        public Media? Media { get; set; }
        public bool HasKeyFrame { get; set; }
        public VideoCodec? ActiveCodec { get; set; }
        public StreamProfile? ActiveProfile { get; set; }
        public StreamProfile? ManualProfile { get; set; }
        public long EventProfileUntilUs { get; set; }
        public List<StreamProfile> DiscoveredProfiles { get; } = [];
        public bool SuppressProfileEvent { get; set; }
        public int Fps { get; set; }
        public double KeyframeRateHz { get; set; }
        public long LastKeyframeUs { get; set; }
        public bool SoloPaused { get; set; }
    }

    private readonly ConcurrentDictionary<int, CameraTile> _tiles = [];
    private readonly ConcurrentDictionary<int, byte> _knownAudioCams = new();
    private readonly MediaPlayer _audioPlayer;
    private readonly Lock _audioLock = new();
    private LiveMediaStream? _audioStream;
    private StreamMediaInput? _audioInput;
    private Media? _audioMedia;
    private AudioCodec? _activeAudioCodec;
    private int? _selectedAudioCam;
    private CancellationTokenSource? _audioReplayCts;
    private Task? _audioReplayTask;
    private int _audioSelectionVersion;
    private bool _hasVirtualIndex;
    private readonly List<ExportQueueJob> _exportQueue = [];
    private readonly Lock _queueLock = new();
    private CancellationTokenSource? _queueCts;
    private Task? _queueRunnerTask;
    private CancellationTokenSource? _singleExportCts;
    private Task? _singleExportTask;
    private CancellationTokenSource? _loadIndexCts;
    private Task? _loadIndexTask;
    private volatile bool _isQueueRunning;
    private volatile bool _isClosing;
    private bool _closingAfterQueue;
    private bool _closingCleanupDone;
    private ExportQueueDialog? _queueDialog;

    internal bool IsClosing => _isClosing;

    public MainForm()
    {
        InitializeComponent();
        _cmbTheme.Items.AddRange([Strings.Theme_System, Strings.Theme_Dark, Strings.Theme_Light]);
        _cmbStreamPolicy.Items.AddRange([Strings.Policy_Auto, Strings.Policy_High, Strings.Policy_Low]);
        _cmbLanguage.Items.AddRange([Strings.Lang_Auto, Strings.Lang_ZhTw, Strings.Lang_En]);
        _cmbLanguage.SelectedIndex = Loc.Normalize(_settings.Language) switch { Loc.TraditionalChinese => 1, Loc.English => 2, _ => 0 };

        _libVlc = new LibVLC();
        _audioPlayer = new MediaPlayer(_libVlc) { EnableMouseInput = false, EnableKeyInput = false };

        _calDays =
        [
            _calDay0, _calDay1, _calDay2, _calDay3, _calDay4, _calDay5, _calDay6,
            _calDay7, _calDay8, _calDay9, _calDay10, _calDay11, _calDay12, _calDay13,
            _calDay14, _calDay15, _calDay16, _calDay17, _calDay18, _calDay19, _calDay20,
            _calDay21, _calDay22, _calDay23, _calDay24, _calDay25, _calDay26, _calDay27,
            _calDay28, _calDay29, _calDay30, _calDay31, _calDay32, _calDay33, _calDay34,
            _calDay35, _calDay36, _calDay37, _calDay38, _calDay39, _calDay40, _calDay41
        ];
        _weekdayLabels = [_lblWeekday0, _lblWeekday1, _lblWeekday2, _lblWeekday3, _lblWeekday4, _lblWeekday5, _lblWeekday6];

        _cmbRate.SelectedIndex = 1;
        ResetAudioOptions(preserveSelection: false);
        _cmbStreamPolicy.SelectedIndex = 0;
        _streamPolicyIndex = 0;
        _soloZoomEnabled = _chkSoloZoom.Checked;
        _cmbTheme.SelectedIndex = ThemeManager.NormalizeMode(_settings.ThemeMode) switch
        {
            "dark" => 1,
            "light" => 2,
            _ => 0
        };

        _btnPrevMonth.Click += (_, _) => { _calMonth = _calMonth.AddMonths(-1); RenderCalendar(); };
        _btnNextMonth.Click += (_, _) => { _calMonth = _calMonth.AddMonths(1); RenderCalendar(); };
        foreach (var dayBtn in _calDays)
        {
            var btn = dayBtn;
            AttachExactColorPaint(btn);
            btn.Click += (_, _) => { if (btn.Tag is DateTime d && _byDay.ContainsKey(d)) SelectDay(d); };
        }
        RenderCalendar();

        for (int cam = 1; cam <= 4; cam++)
            _tiles[cam] = CreateTile(cam);
        RebuildGridLayout();

        _btnOpenImg.Click += async (_, _) =>
        {
            using var dlg = new OpenFileDialog
            {
                Filter = Strings.Open_Filter
            };
            if (dlg.ShowDialog(this) == DialogResult.OK)
                await OpenLocalFileAsync(dlg.FileName);
        };
        _btnOpenMp4Dir.Click += async (_, _) =>
        {
            using var dlg = new FolderBrowserDialog
            {
                Description = Strings.Open_Mp4FolderDesc,
                UseDescriptionForTitle = true
            };
            if (dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.SelectedPath))
                await LoadMp4FolderAsync(dlg.SelectedPath);
        };
        _btnWinDisk.Click += async (_, _) =>
        {
            using var dlg = new WindowsDriveDialog();
            if (dlg.ShowDialog(this) == DialogResult.OK && dlg.SelectedSource is { } src)
            {
                _settings.AddRecent(new RecentSourceEntry("win", src.DisplayName, src.DevicePath, src.DevicePath, src.Model, src.SizeBytes));
                await LoadIndexAsync(src);
            }
        };
        _btnSshDisk.Click += async (_, _) =>
        {
            using var dlg = new SshConnectionDialog(this, _settings);
            if (dlg.ShowDialog(this) == DialogResult.OK && dlg.SelectedSource is { } src)
            {
                _settings.LastSshTarget = src.Destination;
                _settings.AddRecent(new RecentSourceEntry("ssh", src.DisplayName, src.Destination, src.DevicePath, src.ExpectedModel, 0, src.AuthMode, src.PrivateKeyPath));
                await LoadIndexAsync(src);
            }
        };
        _btnRecent.Click += (_, _) => ShowRecentMenu();
        _btnDisconnect.Click += async (_, _) => await DisconnectSourceAsync();
        DragEnter += (_, e) =>
        {
            if (IsBusyIo || _isClosing)
            {
                e.Effect = DragDropEffects.None;
                return;
            }
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0 && (File.Exists(files[0]) || Directory.Exists(files[0])))
                e.Effect = DragDropEffects.Copy;
            else
                e.Effect = DragDropEffects.None;
        };
        DragDrop += async (_, e) =>
        {
            if (IsBusyIo || _isClosing) return;
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
            {
                if (Directory.Exists(files[0]))
                {
                    await LoadMp4FolderAsync(files[0]);
                    return;
                }
                if (!File.Exists(files[0]))
                {
                    MessageBox.Show(this, Strings.Open_DropNotFound, Strings.Open_FailedTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                await OpenLocalFileAsync(files[0]);
            }
        };
        _btnStop.Click += async (_, _) =>
        {
            await StopStreamAsync();
            if (_selectedHour is long h && _cachedComplete && _cachedHourUnix == h && _hourMaxSec >= 0)
            {
                _hasStartedPlaying = false;
                _playStartSecond = _seekBar.Minimum;
                _playPositionSec = _seekBar.Minimum;
                _seekBar.Value = _seekBar.Minimum;
                _lblClock.Text = FormatClockText(h, _seekBar.Minimum);
            }
            else
            {
                ResetPlaybackClockAndSeekBar();
            }
        };
        _btnGrid.Click += (_, _) => SetZoom(null);
        _btnToggleSidebar.Click += (_, _) =>
        {
            _leftPanel.Visible = !_leftPanel.Visible;
            _btnToggleSidebar.Text = _leftPanel.Visible ? Strings.Sidebar_Hide : Strings.Sidebar_Show;
        };
        _btnFfmpeg.Click += (_, _) =>
        {
            using var dlg = new FfmpegSettingsDialog(_settings);
            dlg.ShowDialog(this);
        };
        _btnScanGap.Click += async (_, _) => await ScanUnindexedGapAsync();
        _btnCancelScan.Click += (_, _) => _scanCts?.Cancel();
        _btnSaveIndex.Click += (_, _) => SaveVirtualIndex();
        _btnExport.Click += async (_, _) => await ExportSelectedHourAsync();
        _btnExportQueue.Click += (_, _) => OpenOrFocusExportQueueDialog();
        _btnJump.Click += async (_, _) => await JumpToDateTimeAsync(_dtpJump.Value);
        _dtpJump.ValueChanged += (_, _) =>
        {
            if (_suppressDtpSync) return;
            var d = _dtpJump.Value.Date;
            if (_selectedDay != d) SelectDay(d);
        };
        _btnPauseResume.Click += (_, _) => TogglePauseAll();
        _btnRewind.Click += async (_, _) => { if (_seekBar.Enabled) await SeekToSecondAsync(Math.Max(_seekBar.Minimum, _seekBar.Value - 10)); };
        _btnFastForward.Click += async (_, _) => { if (_seekBar.Enabled) await SeekToSecondAsync(Math.Min(_seekBar.Maximum, _seekBar.Value + 10)); };
        _eventsList.MouseClick += async (_, e) => { if (_eventsList.IndexFromPoint(e.Location) >= 0) await JumpToSelectedEventAsync(); };
        _eventsList.KeyDown += async (_, e) => { if (e.KeyCode == Keys.Enter) { e.Handled = true; e.SuppressKeyPress = true; await JumpToSelectedEventAsync(); } };
        _cmbRate.SelectedIndexChanged += async (_, _) => await ApplyPlaybackRateAsync();
        _cmbAudio.SelectedIndexChanged += async (_, _) => await OnAudioSelectionChangedAsync();
        _cmbStreamPolicy.SelectedIndexChanged += async (_, _) => await OnStreamPolicyChangedAsync();
        _chkSoloZoom.CheckedChanged += (_, _) => ApplySoloZoomPlaybackState();
        _cmbLanguage.SelectedIndexChanged += (_, _) => OnLanguageChanged();
        _cmbTheme.SelectedIndexChanged += (_, _) =>
        {
            _settings.ThemeMode = _cmbTheme.SelectedIndex switch
            {
                1 => "dark",
                2 => "light",
                _ => "system"
            };
            _settings.Save();
            ThemeManager.ApplyColorMode(_settings.ThemeMode);
            ApplyTheme();
        };
        _userPrefHandler = (_, _) =>
        {
            if (ThemeManager.NormalizeMode(_settings.ThemeMode) != "system") return;
            if (!IsHandleCreated || IsDisposed) return;
            try
            {
                BeginInvoke(() =>
                {
                    if (IsDisposed) return;
                    ThemeManager.ApplyColorMode("system");
                    ApplyTheme();
                });
            }
            catch { }
        };
        Microsoft.Win32.SystemEvents.UserPreferenceChanged += _userPrefHandler;
        _seekBar.MouseDown += (_, _) => _isDraggingSeek = true;
        _seekBar.MouseUp += async (_, _) => { _isDraggingSeek = false; await SeekToSecondAsync(_seekBar.Value); };
        _seekBar.KeyUp += async (_, e) =>
        {
            if (e.KeyCode is Keys.Up or Keys.Down or Keys.PageUp or Keys.PageDown or Keys.Home or Keys.End)
                await SeekToSecondAsync(_seekBar.Value);
        };
        _seekBar.Scroll += (_, _) =>
        {
            if (_selectedHour is long h)
                _lblClock.Text = FormatClockText(h, _seekBar.Value);
        };
        _clockTimer.Tick += (_, _) => UpdatePlaybackClock();

        KeyPreview = true;
        // 初始焦點放在主要入口；圖磚在表單顯示後 Visible 才為 true，故在此重新套用空狀態提示。
        Shown += (_, _) => { ActiveControl = _btnOpenImg; RefreshControlStates(); };
        KeyDown += async (_, e) =>
        {
            if (_isClosing || IsDisposed) return;
            if (ActiveControl is TextBox or DateTimePicker or ComboBox) return;
            if (e.KeyCode == Keys.Escape && _zoomedCam is not null) { SetZoom(null); e.Handled = true; }
            else if (e.KeyCode is Keys.Space or Keys.K && _btnPauseResume.Enabled) { TogglePauseAll(); e.Handled = true; e.SuppressKeyPress = true; }
            else if ((e.KeyCode is (>= Keys.D1 and <= Keys.D9) or (>= Keys.NumPad1 and <= Keys.NumPad9)) && (_streamCts is not null || _cachedComplete))
            {
                int cam = e.KeyCode >= Keys.NumPad1 ? e.KeyCode - Keys.NumPad0 : e.KeyCode - Keys.D0;
                if (_tiles.ContainsKey(cam))
                {
                    SetZoom(_zoomedCam == cam ? null : cam);
                    e.Handled = true;
                }
            }
            else if (e.KeyCode == Keys.J && _cmbRate.Enabled && _cmbRate.SelectedIndex > 0) { _cmbRate.SelectedIndex--; e.Handled = true; }
            else if (e.KeyCode == Keys.L && _cmbRate.Enabled && _cmbRate.SelectedIndex < _cmbRate.Items.Count - 1) { _cmbRate.SelectedIndex++; e.Handled = true; }
            else if (e.KeyCode == Keys.Left && _seekBar.Enabled) { e.Handled = true; e.SuppressKeyPress = true; await SeekToSecondAsync(Math.Max(_seekBar.Minimum, _seekBar.Value - 10)); }
            else if (e.KeyCode == Keys.Right && _seekBar.Enabled) { e.Handled = true; e.SuppressKeyPress = true; await SeekToSecondAsync(Math.Min(_seekBar.Maximum, _seekBar.Value + 10)); }
        };
        FormClosing += async (_, e) =>
        {
            _isClosing = true;
            if (!_closingCleanupDone)
            {
                if (_closingAfterQueue) { e.Cancel = true; return; }
                bool hasWork =
                    _queueRunnerTask is { IsCompleted: false } ||
                    _singleExportTask is { IsCompleted: false } ||
                    _loadIndexTask is { IsCompleted: false } ||
                    _scanTask is { IsCompleted: false } ||
                    _audioReplayTask is { IsCompleted: false } ||
                    _streamConsumerTask is { IsCompleted: false } ||
                    _streamDownloadTask is { IsCompleted: false } ||
                    _tiles.Values.Any(t => t.ReplayTask is { IsCompleted: false });
                if (hasWork)
                {
                    e.Cancel = true;
                    _closingAfterQueue = true;
                    Enabled = false;
                    _lblStatus.Text = Strings.Main_Closing;
                    _scanCts?.Cancel();
                    _singleExportCts?.Cancel();
                    _loadIndexCts?.Cancel();
                    _queueCts?.Cancel();
                    _audioReplayCts?.Cancel();
                    _streamCts?.Cancel();
                    foreach (var tile in _tiles.Values)
                        tile.ReplayCts?.Cancel();
                    await CancelAndWaitQueueAsync();
                    if (_singleExportTask is not null)
                    {
                        try { await _singleExportTask; } catch { }
                    }
                    if (_loadIndexTask is not null)
                    {
                        try { await _loadIndexTask; } catch { }
                    }
                    if (_scanTask is not null)
                    {
                        try { await _scanTask; } catch { }
                    }
                    await StopAudioReplayAsync();
                    await StopStreamAsync();
                    _closingCleanupDone = true;
                    Close();
                    return;
                }
            }
            if (_userPrefHandler is not null)
            {
                Microsoft.Win32.SystemEvents.UserPreferenceChanged -= _userPrefHandler;
                _userPrefHandler = null;
            }
            _clockTimer.Stop();
            _clockTimer.Dispose();
            _scanCts?.Cancel();
            _scanCts?.Dispose();
            _scanCts = null;
            _singleExportCts?.Cancel();
            _singleExportCts?.Dispose();
            _singleExportCts = null;
            _loadIndexCts?.Cancel();
            _loadIndexCts?.Dispose();
            _loadIndexCts = null;
            _audioReplayCts?.Cancel();
            _audioReplayCts?.Dispose();
            _audioReplayCts = null;
            _queueCts?.Cancel();
            _queueCts?.Dispose();
            _queueCts = null;
            if (_queueDialog is not null && !_queueDialog.IsDisposed)
            {
                _queueDialog.Close();
                _queueDialog.Dispose();
                _queueDialog = null;
            }
            StopStream();
            _source?.Dispose();
            _audioPlayer.Dispose();
            foreach (var t in _tiles.Values)
            {
                t.ReplayGate.Dispose();
                t.Player.Dispose();
            }
            _libVlc.Dispose();
        };

        ApplyTheme();
        RefreshControlStates();
    }

    private bool IsBusyIo =>
        _loadIndexTask is { IsCompleted: false } ||
        _scanTask is { IsCompleted: false } ||
        _singleExportTask is { IsCompleted: false } ||
        _isQueueRunning;

    internal bool HasActiveSourceForQueue => _source is not null;
    internal bool CanStartQueueFromDialog => !IsBusyIo && _source is not null && !_isClosing && !IsDisposed;

    private void RefreshControlStates()
    {
        if (IsDisposed) return;
        bool closing = _isClosing || IsDisposed;
        bool hasSource = _source is not null;
        bool hasIndex = _index.Count > 0;
        bool isLoading = _loadIndexTask is { IsCompleted: false };
        bool isScanning = _scanTask is { IsCompleted: false };
        bool isSingleExporting = _singleExportTask is { IsCompleted: false };
        bool isQueueRunning = _isQueueRunning;
        bool isBusyIo = isLoading || isScanning || isSingleExporting || isQueueRunning;
        bool isStreaming = _streamCts is not null;
        bool hasSelectedHour = _selectedHour is long h && _index.ContainsKey(h);
        bool hasCache = hasSelectedHour && _cachedHourUnix == _selectedHour && _cachedComplete && _cachedPackets.Count > 0;

        AllowDrop = !closing && !isBusyIo;
        _btnOpenImg.Enabled = !closing && !isBusyIo;
        _btnOpenMp4Dir.Enabled = !closing && !isBusyIo;
        _btnWinDisk.Enabled = !closing && !isBusyIo;
        _btnSshDisk.Enabled = !closing && !isBusyIo;
        _btnRecent.Enabled = !closing && !isBusyIo;
        _btnDisconnect.Enabled = !closing && !isLoading && !isScanning && !isSingleExporting && (hasSource || hasIndex || IsMp4FolderMode);
        _btnScanGap.Enabled = !closing && !isBusyIo && hasSource;
        _btnCancelScan.Enabled = !closing && isScanning;
        _btnSaveIndex.Enabled = !closing && !isLoading && hasIndex && !IsMp4FolderMode;
        _btnExport.Enabled = !closing && !isBusyIo && hasSource && hasSelectedHour;
        _btnExportQueue.Enabled = !closing && !isLoading && !isScanning && !isSingleExporting && hasSource && hasIndex;
        _btnStop.Enabled = !closing && !isBusyIo && isStreaming;
        _btnPauseResume.Enabled = !closing && !isBusyIo && isStreaming;
        _btnRewind.Enabled = !closing && !isBusyIo && isStreaming;
        _btnFastForward.Enabled = !closing && !isBusyIo && isStreaming;
        _seekBar.Enabled = !closing && !isBusyIo && isStreaming;
        _btnGrid.Enabled = !closing && _zoomedCam is not null;
        _dtpJump.Enabled = !closing && !isBusyIo && hasIndex;
        _eventsList.Enabled = !closing && !isBusyIo && (hasCache || IsMp4FolderMode) && _eventsList.Items.Count > 0;
        _btnJump.Enabled = !closing && !isBusyIo && hasIndex;
        _cmbRate.Enabled = !closing && (isStreaming || hasCache);
        _cmbAudio.Enabled = !closing && (isStreaming || hasCache);
        _cmbStreamPolicy.Enabled = !closing && (isStreaming || hasCache);
        _chkSoloZoom.Enabled = !closing && (isStreaming || hasCache);
        _btnToggleSidebar.Enabled = !closing;
        _cmbTheme.Enabled = !closing;

        _btnPrevMonth.Enabled = !closing && !isBusyIo && hasIndex;
        _btnNextMonth.Enabled = !closing && !isBusyIo && hasIndex;
        foreach (var btn in _calDays)
        {
            bool hasData = btn.Tag is DateTime d && _byDay.TryGetValue(d, out var list) && list.Count > 0;
            btn.Enabled = !closing && !isBusyIo && hasData;
        }
        foreach (Button btn in _hoursPanel.Controls.OfType<Button>())
            btn.Enabled = !closing && !isBusyIo && hasIndex;

        foreach (var tile in _tiles.Values)
        {
            tile.ProfileSelector.Enabled = !closing && (isStreaming || hasCache);
            if (tile.EmptyLabel.Visible)
            {
                string hint = !(hasIndex || hasSource) ? Strings.Tile_NoSourceHint
                    : !isStreaming ? Strings.Tile_SelectHourHint
                    : Strings.Tile_NoVideo;
                if (tile.EmptyLabel.Text != hint) tile.EmptyLabel.Text = hint;
            }
            tile.ZoomButton.Enabled = !closing;
        }

        if (_queueDialog is { IsDisposed: false })
            _queueDialog.RefreshQueue();
    }
}
