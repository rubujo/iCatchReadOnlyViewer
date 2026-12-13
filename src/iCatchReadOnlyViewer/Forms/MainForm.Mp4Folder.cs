using System.ComponentModel;

namespace iCatchReadOnlyViewer;

// 防止 Visual Studio 將此 partial 檔當成表單開啟設計工具（設計工具只會處理檔案中的第一個型別）。
[DesignerCategory("")]
internal static class MainFormMp4FolderDesignerGuard;

// MP4 資料夾模式
public sealed partial class MainForm
{
    internal static readonly Regex Mp4FullRegex = new(
        @"^([0-9]{4}-[0-9]{2}-[0-9]{2})_([0-9]{2})00_cam([0-9]{1,3})_(h264|hevc)_([0-9]{1,5})x([0-9]{1,5})(?:coded)?_([0-9]{1,3})fps\.mp4$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);
    internal static readonly Regex Mp4EventRegex = new(
        @"^([0-9]{4}-[0-9]{2}-[0-9]{2})_([0-9]{2})([0-5][0-9])([0-5][0-9])_cam([0-9]{1,3})_([0-9]{1,5})x([0-9]{1,5})(?:_(h264|hevc))?(?:_[0-9]{1,3})?\.mp4$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static bool TryParseMp4File(string fullPath, out Mp4FileEntry? entry)
    {
        entry = null;
        string name = Path.GetFileName(fullPath);
        bool isFullFolder = fullPath.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .SkipLast(1)
            .Any(seg => seg.Equals("FullHours", StringComparison.OrdinalIgnoreCase));

        var mFull = Mp4FullRegex.Match(name);
        if (mFull.Success)
        {
            if (!DateTime.TryParseExact($"{mFull.Groups[1].Value} {mFull.Groups[2].Value}:00:00", "yyyy-MM-dd HH:mm:ss",
                    System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var dtLocal))
                return false;
            var dto = new DateTimeOffset(DateTime.SpecifyKind(dtLocal, DateTimeKind.Unspecified), ICatchParser.TaipeiOffset);
            long hourUnix = dto.ToUnixTimeSeconds();
            int cam = int.Parse(mFull.Groups[3].Value);
            if (cam < 1 || cam > MaxCameraNumber) return false;
            var codec = mFull.Groups[4].Value.Equals("hevc", StringComparison.OrdinalIgnoreCase) ? VideoCodec.Hevc : VideoCodec.H264;
            int w = int.Parse(mFull.Groups[5].Value);
            int h = int.Parse(mFull.Groups[6].Value);
            int fps = int.Parse(mFull.Groups[7].Value);
            entry = new Mp4FileEntry(fullPath, hourUnix, cam, codec, w, h, fps, isFullFolder, false, 0);
            return true;
        }

        var mEv = Mp4EventRegex.Match(name);
        if (mEv.Success)
        {
            if (!DateTime.TryParseExact($"{mEv.Groups[1].Value} {mEv.Groups[2].Value}:00:00", "yyyy-MM-dd HH:mm:ss",
                    System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var dtLocal))
                return false;
            var dto = new DateTimeOffset(DateTime.SpecifyKind(dtLocal, DateTimeKind.Unspecified), ICatchParser.TaipeiOffset);
            long hourUnix = dto.ToUnixTimeSeconds();
            int mm = int.Parse(mEv.Groups[3].Value);
            int ss = int.Parse(mEv.Groups[4].Value);
            int cam = int.Parse(mEv.Groups[5].Value);
            if (cam < 1 || cam > MaxCameraNumber) return false;
            int w = int.Parse(mEv.Groups[6].Value);
            int h = int.Parse(mEv.Groups[7].Value);
            var codec = mEv.Groups[8].Success && mEv.Groups[8].Value.Equals("hevc", StringComparison.OrdinalIgnoreCase)
                ? VideoCodec.Hevc
                : VideoCodec.H264;
            entry = new Mp4FileEntry(fullPath, hourUnix, cam, codec, w, h, 10, false, true, mm * 60 + ss);
            return true;
        }
        return false;
    }

    private static List<Mp4FileEntry> RankMp4Options(IEnumerable<Mp4FileEntry> list) =>
        [.. list
            .OrderByDescending(e => e.IsFull ? 1 : 0)
            .ThenBy(e => e.IsEvent ? 1 : 0)
            .ThenBy(e => e.Codec == VideoCodec.H264 ? 0 : 1)
            .ThenByDescending(e => e.PixelArea)
            .ThenByDescending(e => e.Fps)
            .ThenBy(e => e.OffsetSec)];

    private async Task LoadMp4FolderAsync(string rootDir)
    {
        if (IsBusyIo || _isClosing || IsDisposed) return;
        await StopAudioReplayAsync();
        await StopStreamAsync();
        if (_isClosing || IsDisposed) return;
        if (!Directory.Exists(rootDir))
        {
            MessageBox.Show(this, Loc.F(Strings.Src_FolderNotFound, rootDir), Strings.Src_RecentTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        ClearExportQueue();
        ResetDynamicCameras();

        _source?.Dispose();
        _source = null;
        _cachedHourUnix = null;
        _cachedPackets = [];
        _cachedAudioPackets = [];
        _cachedComplete = false;
        _selectedHour = null;
        _eventsList.Items.Clear();
        ResetPlaybackClockAndSeekBar();

        _lblStatus.Text = Loc.F(Strings.Mp4_Scanning, rootDir);
        var byHour = new Dictionary<long, List<Mp4FileEntry>>();
        var cams = new SortedSet<int>();
        int totalFiles = 0;

        try
        {
            await Task.Run(() =>
            {
                var enumOpts = new EnumerationOptions
                {
                    RecurseSubdirectories = true,
                    IgnoreInaccessible = true,
                    MatchCasing = MatchCasing.CaseInsensitive
                };
                foreach (string file in Directory.EnumerateFiles(rootDir, "*.mp4", enumOpts))
                {
                    if (!TryParseMp4File(file, out var item) || item is null) continue;
                    if (!byHour.TryGetValue(item.HourUnix, out var list))
                    {
                        list = [];
                        byHour[item.HourUnix] = list;
                    }
                    list.Add(item);
                    cams.Add(item.Camera);
                    totalFiles++;
                }
            });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // 列舉途中資料夾變得無法存取（例如網路磁碟中斷、路徑過長）：提示後放棄載入，而不是讓例外傳到全域處理常式。
            if (!_isClosing && !IsDisposed)
            {
                _lblStatus.Text = Loc.F(Strings.Src_FolderNotFound, rootDir);
                MessageBox.Show(this, ex.Message, Strings.Open_FailedTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                await DisconnectSourceAsync(); // 前面已清掉舊來源，這裡讓畫面狀態與之一致
            }
            return;
        }

        if (_isClosing || IsDisposed) return;

        _mp4RootDir = rootDir;
        _mp4HourFiles = byHour;
        _mp4ActiveFiles.Clear();
        _index = new SortedDictionary<long, HourEntry>();
        foreach (long hourUnix in byHour.Keys)
        {
            var dt = DateTimeOffset.FromUnixTimeSeconds(hourUnix).ToOffset(ICatchParser.TaipeiOffset);
            _index[hourUnix] = new HourEntry(hourUnix, dt, 0, 0, -1);
        }
        _hasVirtualIndex = false;
        _hasLoadedSource = true;
        _lblSource.Text = Loc.F(Strings.Mp4_FolderLabel, Path.GetFileName(rootDir));
        ApplySourceLabelTheme(ThemeManager.GetPalette(_settings.ThemeMode));

        foreach (int cam in cams)
        {
            EnsureCameraTile(cam);
            EnsureAudioOption(cam);
        }

        _settings.AddRecent(new RecentSourceEntry("mp4dir", Loc.F(Strings.Mp4_FolderLabel, Path.GetFileName(rootDir)), rootDir));
        RebuildDayMapAndRefresh(totalFiles > 0
            ? Loc.F(Strings.Mp4_Loaded, totalFiles, _index.Count, cams.Count)
            : Loc.F(Strings.Mp4_NoneFound, rootDir));
    }

    private async Task StartMp4HourPreviewAsync(HourEntry entry, int targetSecond = 0, (int Cam, Mp4FileEntry Event)? eventOverride = null)
    {
        if (_isClosing || IsDisposed) return;
        int myGen = Interlocked.Increment(ref _streamGeneration);
        await StopAudioReplayAsync();
        await StopStreamAsync();
        if (myGen != Volatile.Read(ref _streamGeneration) || _isClosing || IsDisposed)
            return;

        _selectedHour = entry.HourUnix;
        HighlightHourButtons();
        _hasStartedPlaying = false;
        _hourMinSec = 0;
        _hourMaxSec = 3599;
        _seekBar.Minimum = 0;
        _seekBar.Maximum = 3599;
        targetSecond = Math.Clamp(targetSecond, 0, 3599);
        _playStartSecond = targetSecond;
        _playPositionSec = targetSecond;
        _lastClockTickMs = Environment.TickCount64;
        _activePlayRate = _playbackRate;
        _seekBar.Value = targetSecond;
        _lblClock.Text = FormatClockText(entry.HourUnix, targetSecond);
        SetDtpJumpValue(entry.TaipeiTime.AddSeconds(targetSecond).DateTime);
        _mp4ActiveFiles.Clear();

        var cts = new CancellationTokenSource();
        _streamCts = cts;
        _clockTimer.Start();

        var files = _mp4HourFiles.TryGetValue(entry.HourUnix, out var list) ? list : [];
        var events = files
            .Where(f => f.IsEvent)
            .OrderBy(f => f.OffsetSec)
            .ThenBy(f => f.Camera)
            .Select(f =>
            {
                long sUs = (entry.HourUnix + f.OffsetSec) * 1_000_000L;
                return new HourEventSegment(f.Camera, f.Codec, f.Width, f.Height, f.Fps, sUs, sUs, f.OffsetSec, 0);
            })
            .ToList();
        PopulateHourEventsList(entry.HourUnix, events);

        foreach (var grp in files.GroupBy(f => f.Camera).OrderBy(g => g.Key))
        {
            var tile = EnsureCameraTile(grp.Key);
            if (tile is null) continue;
            var ranked = RankMp4Options(grp);
            tile.SuppressProfileEvent = true;
            try
            {
                tile.ProfileSelector.Items.Clear();
                foreach (var opt in ranked)
                    tile.ProfileSelector.Items.Add(opt);
                var chosen = eventOverride is var (evCam, evMp4) && evCam == grp.Key
                    ? evMp4
                    : ranked[0];
                tile.ProfileSelector.SelectedItem = chosen;
                tile.ProfileSelector.Visible = ranked.Count > 1;
                await PlayMp4OnTileAsync(tile, chosen, chosen.IsFull ? targetSecond : 0);
                // 等待期間若使用者已切換到別的小時／停止，放棄這一輪，避免兩輪播放交錯。
                if (myGen != Volatile.Read(ref _streamGeneration) || _isClosing || IsDisposed)
                    return;
                RefreshTileMp4Visual(tile, chosen);
            }
            finally
            {
                tile.SuppressProfileEvent = false;
            }
        }

        RefreshControlStates();
        _lblStatus.Text = eventOverride is var (ovCam, _)
            ? Loc.F(Strings.Mp4_PlayingEvent, ovCam, entry.TaipeiTime.AddSeconds(targetSecond))
            : Loc.F(Strings.Mp4_Playing, entry.TaipeiTime.AddSeconds(targetSecond), _playbackRate);
    }

    private async Task PlayMp4OnTileAsync(CameraTile tile, Mp4FileEntry mp4, int targetSecond)
    {
        DisposeTileStream(tile, resetKeyframeStats: true);
        _mp4ActiveFiles[tile.Camera] = mp4;
        tile.EmptyLabel.Visible = false;
        tile.View.Visible = true;
        var media = new Media(_libVlc, mp4.FullPath, FromType.FromPath);
        tile.Media = media;
        tile.Player.Mute = _activePlayRate != 1.0f || _selectedAudioCam != tile.Camera;
        tile.Player.Play(media);
        tile.Player.SetRate(_playbackRate);
        if (targetSecond > 0)
        {
            for (int i = 0; i < 20 && !IsDisposed; i++)
            {
                await Task.Delay(50);
                if (tile.Player.IsSeekable || tile.Player.IsPlaying)
                {
                    tile.Player.Time = targetSecond * 1000L;
                    break;
                }
            }
        }
        if (_isPaused)
            tile.Player.SetPause(true);
    }

    private void RefreshTileMp4Visual(CameraTile tile, Mp4FileEntry mp4)
    {
        tile.EventProfileUntilUs = mp4.IsEvent ? 1L : 0L;
        string title = mp4.IsEvent ? Loc.F(Strings.Tile_TitleEvent, tile.Camera) : $"CAM {tile.Camera:D2}";
        tile.Title.Text = title;
        var p = ThemeManager.GetPalette(_settings.ThemeMode);
        tile.Title.ForeColor = mp4.IsEvent ? p.WarningFore : p.TileHeaderFore;
    }
}
