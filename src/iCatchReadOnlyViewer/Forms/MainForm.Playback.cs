using System.ComponentModel;

namespace iCatchReadOnlyViewer;

// 防止 Visual Studio 將此 partial 檔當成表單開啟設計工具（設計工具只會處理檔案中的第一個型別）。
[DesignerCategory("")]
internal static class MainFormPlaybackDesignerGuard;

// 播放控制：倍速、時鐘、跳轉、暫停、停止與音訊選擇
public sealed partial class MainForm
{
    private async Task ReplayTileFromCacheAsync(CameraTile tile)
    {
        if (_selectedHour is not long hourUnix || _cachedHourUnix != hourUnix || !_cachedComplete || _cachedPackets.Count == 0)
            return;

        int myReplayGen = Interlocked.Increment(ref tile.ReplayGeneration);
        var outerCt = _streamCts?.Token ?? CancellationToken.None;
        tile.ReplayCts?.Cancel();

        try
        {
            await tile.ReplayGate.WaitAsync(outerCt);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (ObjectDisposedException)
        {
            return;
        }

        try
        {
            if (myReplayGen != Volatile.Read(ref tile.ReplayGeneration) || outerCt.IsCancellationRequested || _isClosing || IsDisposed)
                return;

            var targetProfile = SelectPreferredProfile(tile);
            int targetSecond = _seekBar.Value;
            var cached = _cachedPackets;

            var prevCts = tile.ReplayCts;
            var prevTask = tile.ReplayTask;
            tile.ReplayCts = null;
            tile.ReplayTask = null;
            if (prevCts is not null)
            {
                prevCts.Cancel();
                if (prevTask is not null)
                {
                    try { await prevTask; }
                    catch (OperationCanceledException) { }
                }
                prevCts.Dispose();
            }

            if (myReplayGen != Volatile.Read(ref tile.ReplayGeneration) || outerCt.IsCancellationRequested || _isClosing || IsDisposed)
                return;

            tile.ReplayCts = CancellationTokenSource.CreateLinkedTokenSource(outerCt);
            var ct = tile.ReplayCts.Token;

            DisposeTileStream(tile, resetKeyframeStats: true);

            int startIdx = 0;
            for (int idx = 0; idx < cached.Count; idx++)
            {
                var p = cached[idx];
                if (p.Camera != tile.Camera) continue;
                if (targetProfile is not null && (p.Codec != targetProfile.Codec || p.Width != targetProfile.Width || p.Height != targetProfile.Height))
                    continue;
                int sec = (int)(p.Us / 1_000_000L - hourUnix);
                if (sec > targetSecond) break;
                if (ICatchParser.IsKeyFramePacket(p)) startIdx = idx;
            }

            double estKfHz = EstimateKeyframeRateHz(cached, tile.Camera, targetProfile, startIdx);
            tile.KeyframeRateHz = estKfHz;
            _estimatedKfRates[tile.Camera] = estKfHz;

            var replayTask = Task.Run(() =>
            {
                int fed = 0;
                long targetUs = hourUnix * 1_000_000L + targetSecond * 1_000_000L;
                long paceBaseUs = targetUs;
                long prevPktUs = 0;
                var sw = System.Diagnostics.Stopwatch.StartNew();
                for (int idx = startIdx; idx < cached.Count; idx++)
                {
                    ct.ThrowIfCancellationRequested();
                    var p = cached[idx];
                    if (p.Camera != tile.Camera) continue;
                    if (targetProfile is not null && (p.Codec != targetProfile.Codec || p.Width != targetProfile.Width || p.Height != targetProfile.Height))
                        continue;
                    if (IsTrickPlayRate(_activePlayRate) && !ICatchParser.IsTrickPlayPacket(p))
                        continue;
                    WaitForPacketPace(p.Us, p.Camera, targetUs, ref paceBaseUs, ref prevPktUs, sw, ct);
                    FeedVideoPacket(p, hourUnix, 0, ref fed, ct);
                }
            }, ct);
            tile.ReplayTask = replayTask;

            try
            {
                await replayTask;
                lock (tile.StreamLock)
                    tile.Stream?.Finish();
            }
            catch (OperationCanceledException) { }
            finally
            {
                if (ReferenceEquals(tile.ReplayTask, replayTask))
                    tile.ReplayTask = null;
            }
        }
        finally
        {
            try { tile.ReplayGate.Release(); }
            catch (ObjectDisposedException) { }
        }
    }

    private async Task ApplyPlaybackRateAsync()
    {
        int idx = Math.Clamp(_cmbRate.SelectedIndex, 0, PlaybackRates.Length - 1);
        _playbackRate = PlaybackRates[idx];

        if (IsMp4FolderMode)
        {
            _activePlayRate = _playbackRate;
            foreach (var tile in _tiles.Values)
            {
                if (tile.Media is not null)
                {
                    tile.Player.SetRate(_playbackRate);
                    tile.Player.Mute = _playbackRate != 1.0f || _selectedAudioCam != tile.Camera;
                }
            }
            _lblStatus.Text = Loc.F(Strings.Play_Mp4RateChanged, _playbackRate);
            return;
        }

        if (_selectedHour is long hourUnix && _cachedHourUnix == hourUnix && _cachedComplete && _cachedPackets.Count > 0)
        {
            int curSec = Math.Clamp((int)_playPositionSec, 0, 3599);
            await SeekToSecondAsync(curSec);
            return;
        }

        if (_streamConsumerTask is { IsCompleted: false })
        {
            _activePlayRate = _playbackRate;
            Interlocked.Exchange(ref _paceResetRequested, 1);
            if (_isPaused)
            {
                _isPaused = false;
                _btnPauseResume.Text = Strings.Play_PauseAll;
                _lastClockTickMs = Environment.TickCount64;
            }
            if (_activePlayRate != 1.0f)
                StopAudioStream();
            foreach (var tile in _tiles.Values)
                DisposeTileStream(tile, resetKeyframeStats: false);
            _lblStatus.Text = Loc.F(Strings.Play_RateChanged, _playbackRate, IsTrickPlayRate(_activePlayRate) ? Strings.Play_KeyframesOnly : Strings.Play_AllFrames);
        }
    }

    private void DisposeTileStream(CameraTile tile, bool resetKeyframeStats)
    {
        LiveMediaStream? oldStream;
        lock (tile.StreamLock)
        {
            oldStream = tile.Stream;
            tile.Stream = null;
            tile.HasKeyFrame = false;
            tile.SoloPaused = false;
            tile.ActiveCodec = null;
            tile.ActiveProfile = null;
            if (resetKeyframeStats)
            {
                tile.KeyframeRateHz = 0;
                tile.LastKeyframeUs = 0;
            }
        }
        oldStream?.Finish();
        tile.Player.Stop();
        tile.Media?.Dispose();
        tile.Input?.Dispose();
        oldStream?.Dispose();
        tile.Media = null;
        tile.Input = null;
    }

    private static double EstimateKeyframeRateHz(IReadOnlyList<VideoPacket> packets, int camera, StreamProfile? profile, int startIdx = 0)
    {
        long prevUs = 0;
        long sumDeltaUs = 0;
        int deltaCount = 0;
        int keyframes = 0;
        for (int i = Math.Max(0, startIdx); i < packets.Count && keyframes < 16; i++)
        {
            var p = packets[i];
            if (p.Camera != camera) continue;
            if (profile is not null && (p.Codec != profile.Codec || p.Width != profile.Width || p.Height != profile.Height))
                continue;
            if (!ICatchParser.IsKeyFramePacket(p)) continue;
            keyframes++;
            if (prevUs > 0)
            {
                long delta = p.Us - prevUs;
                if (delta is >= 100_000L and <= 30_000_000L)
                {
                    sumDeltaUs += delta;
                    deltaCount++;
                }
            }
            prevUs = p.Us;
        }
        return deltaCount > 0 ? 1_000_000.0 / (sumDeltaUs / (double)deltaCount) : 1.0;
    }

    private async Task OnAudioSelectionChangedAsync()
    {
        int myVersion = Interlocked.Increment(ref _audioSelectionVersion);
        _selectedAudioCam = _cmbAudio.SelectedItem is AudioOption opt ? opt.Cam : null;
        if (IsMp4FolderMode)
        {
            foreach (var tile in _tiles.Values)
            {
                if (tile.Media is not null)
                    tile.Player.Mute = _activePlayRate != 1.0f || _selectedAudioCam != tile.Camera;
            }
            return;
        }
        await StopAudioReplayAsync();
        if (myVersion != Volatile.Read(ref _audioSelectionVersion) || _isClosing || IsDisposed)
            return;
        StopAudioStream();
        if (_activePlayRate == 1.0f && _selectedAudioCam is not null && _selectedHour is long hourUnix && _cachedHourUnix == hourUnix && _cachedComplete && _cachedPackets.Count > 0)
        {
            await SeekToSecondAsync(Math.Clamp((int)_playPositionSec, 0, 3599));
        }
    }

    private async Task StopAudioReplayAsync()
    {
        var cts = _audioReplayCts;
        var task = _audioReplayTask;
        _audioReplayCts = null;
        _audioReplayTask = null;
        if (cts is not null)
        {
            cts.Cancel();
            if (task is not null)
            {
                try { await task; }
                catch (OperationCanceledException) { }
            }
            cts.Dispose();
        }
    }

    private void StopAudioStream()
    {
        _audioReplayCts?.Cancel();
        LiveMediaStream? oldStream;
        lock (_audioLock)
        {
            oldStream = _audioStream;
            _audioStream = null;
            _activeAudioCodec = null;
        }
        oldStream?.Finish();
        _audioPlayer.Stop();
        _audioMedia?.Dispose();
        _audioInput?.Dispose();
        oldStream?.Dispose();
        _audioMedia = null;
        _audioInput = null;
    }

    private async Task StopStreamAsync()
    {
        _clockTimer.Stop();
        var streamCts = _streamCts;
        var consumerTask = _streamConsumerTask;
        var downloadTask = _streamDownloadTask;
        _streamCts = null;
        _streamConsumerTask = null;
        _streamDownloadTask = null;

        streamCts?.Cancel();
        foreach (var tile in _tiles.Values)
            tile.ReplayCts?.Cancel();

        var waitTasks = new List<Task>();
        if (downloadTask is not null) waitTasks.Add(downloadTask);
        if (consumerTask is not null) waitTasks.Add(consumerTask);
        foreach (var tile in _tiles.Values)
        {
            if (tile.ReplayTask is { } rt)
                waitTasks.Add(rt);
        }
        if (waitTasks.Count > 0)
        {
            try { await Task.WhenAll(waitTasks); }
            catch { }
        }
        streamCts?.Dispose();
        StopStream();
    }

    private void StopStream()
    {
        _clockTimer.Stop();
        _streamCts?.Cancel();
        _streamCts?.Dispose();
        _streamCts = null;
        _isPaused = false;
        _btnPauseResume.Text = Strings.Play_PauseAll;
        _btnPauseResume.Enabled = false;
        _seekBar.Enabled = false;
        StopAudioStream();

        foreach (var tile in _tiles.Values)
        {
            tile.ReplayCts?.Cancel();
            tile.ReplayCts?.Dispose();
            tile.ReplayCts = null;
            tile.ReplayTask = null;
            DisposeTileStream(tile, resetKeyframeStats: true);
            tile.EventProfileUntilUs = 0;
            tile.ManualProfile = null;
            lock (tile.DiscoveredProfiles) tile.DiscoveredProfiles.Clear();
            tile.SuppressProfileEvent = true;
            tile.ProfileSelector.Items.Clear();
            tile.ProfileSelector.Visible = false;
            tile.SuppressProfileEvent = false;
            tile.View.Visible = false;
            tile.EmptyLabel.Visible = true;
            tile.Title.Text = $"CAM {tile.Camera:D2}";
            tile.Title.ForeColor = ThemeManager.GetPalette(_settings.ThemeMode).TileHeaderFore;
        }
        _btnStop.Enabled = false;
        RefreshControlStates();
    }

    private void TogglePauseAll()
    {
        _isPaused = !_isPaused;
        foreach (var tile in _tiles.Values)
        {
            if (tile.Stream is not null || tile.Media is not null)
                tile.Player.SetPause(_isPaused);
        }
        if (_audioStream is not null)
            _audioPlayer.SetPause(_isPaused);
        _btnPauseResume.Text = _isPaused ? Strings.Play_ResumeAll : Strings.Play_PauseAll;
        _lastClockTickMs = Environment.TickCount64;
    }

    private void UpdatePlaybackClock()
    {
        if (_isPaused || _isDraggingSeek || _selectedHour is not long hourUnix) return;
        long nowMs = Environment.TickCount64;
        long dtMs = Math.Max(0, nowMs - _lastClockTickMs);
        _lastClockTickMs = nowMs;

        var playingTiles = _tiles.Values.Where(t => (t.Stream is not null || t.Media is not null) && t.Player.IsPlaying).ToList();
        if (playingTiles.Count > 0)
        {
            _hasStartedPlaying = true;
        }
        else
        {
            if (_hasStartedPlaying && _cachedComplete && _hourMaxSec >= 0 && _playPositionSec >= _hourMaxSec - 2)
            {
                _playPositionSec = _hourMaxSec;
                int endSec = Math.Clamp(_hourMaxSec, _seekBar.Minimum, _seekBar.Maximum);
                if (_seekBar.Value != endSec) _seekBar.Value = endSec;
                string endedText = FormatClockText(hourUnix, endSec, ended: true);
                if (_lblClock.Text != endedText) _lblClock.Text = endedText;
                _clockTimer.Stop();
            }
            return;
        }

        if (IsMp4FolderMode)
        {
            var fullTile = playingTiles.FirstOrDefault(t => _mp4ActiveFiles.TryGetValue(t.Camera, out var mf) && mf.IsFull);
            if (fullTile is not null && fullTile.Player.Time >= 0)
                _playPositionSec = fullTile.Player.Time / 1000.0;
        }
        else
        {
            long readUs = playingTiles.Max(t => t.Stream?.LastReadUs ?? 0);
            if (readUs > 0)
            {
                long lagCompUs = Math.Min((long)(150_000.0 * Math.Max(1f, _activePlayRate)), 1_500_000L);
                long displayUs = Math.Max(hourUnix * 1_000_000L, readUs - lagCompUs);
                _playPositionSec = (displayUs - hourUnix * 1_000_000L) / 1_000_000.0;
            }
            else
            {
                long vlcMs = playingTiles[0].Player.Time;
                if (vlcMs > 0)
                {
                    double estSec = _playStartSecond + (vlcMs * _activePlayRate / 1000.0);
                    if (estSec > _playPositionSec)
                        _playPositionSec = estSec;
                }
                else
                    _playPositionSec += (dtMs / 1000.0) * _activePlayRate;
            }
        }

        int curSec = Math.Clamp((int)_playPositionSec, _seekBar.Minimum, _seekBar.Maximum);
        if (_seekBar.Value != curSec)
            _seekBar.Value = curSec;
        string clockText = FormatClockText(hourUnix, curSec);
        if (_lblClock.Text != clockText)
            _lblClock.Text = clockText;
    }

    private void UpdateHourSpanFromPackets(long hourUnix, List<VideoPacket> packets)
    {
        if (packets.Count == 0) return;
        int minSec = 3599, maxSec = 0;
        foreach (var p in packets)
        {
            int s = (int)(p.Us / 1_000_000L - hourUnix);
            if (s < 0 || s > 3599) continue;
            if (s < minSec) minSec = s;
            if (s > maxSec) maxSec = s;
        }
        if (maxSec < minSec) return;
        _hourMinSec = minSec;
        _hourMaxSec = maxSec;
        // TrackBar.Value 超出「目前」範圍會丟 ArgumentOutOfRangeException：
        // 先放寬為整點範圍，再設定值，最後才縮到實際範圍。
        int clamped = Math.Clamp(_seekBar.Value, minSec, maxSec);
        _seekBar.Minimum = 0;
        _seekBar.Maximum = 3599;
        _seekBar.Value = clamped;
        _seekBar.Minimum = minSec;
        _seekBar.Maximum = maxSec;
    }

    private void ResetPlaybackClockAndSeekBar()
    {
        _hourMinSec = 0;
        _hourMaxSec = -1;
        _hasStartedPlaying = false;
        _playStartSecond = 0;
        _playPositionSec = 0;
        _seekBar.Minimum = 0;
        _seekBar.Maximum = 3599;
        _seekBar.Value = 0;
        _lblClock.Text = "--:--:--";
    }

    private string FormatClockText(long hourUnix, int curSec, bool ended = false)
    {
        var baseDto = DateTimeOffset.FromUnixTimeSeconds(hourUnix).ToOffset(ICatchParser.TaipeiOffset);
        string curStr = baseDto.AddSeconds(curSec).ToString("HH:mm:ss");
        if (_hourMaxSec < 0 || _hourMaxSec < _hourMinSec)
            return curStr;
        int spanSec = Math.Max(1, _hourMaxSec - _hourMinSec + 1);
        string durStr = $"{spanSec / 60:D2}m{spanSec % 60:D2}s";
        string endStr = baseDto.AddSeconds(_hourMaxSec).ToString("HH:mm:ss");
        string rangeStr = _hourMinSec > 10 ? $"{baseDto.AddSeconds(_hourMinSec):HH:mm:ss}~{endStr}" : endStr;
        return ended
            ? Loc.F(Strings.Play_Ended, curStr, rangeStr, durStr)
            : $"{curStr} / {rangeStr} ({durStr})";
    }

    private async Task JumpToDateTimeAsync(DateTime targetTaipei)
    {
        if (IsBusyIo || _isClosing || IsDisposed) return;
        var dto = new DateTimeOffset(DateTime.SpecifyKind(targetTaipei, DateTimeKind.Unspecified), ICatchParser.TaipeiOffset);
        long unix = dto.ToUnixTimeSeconds();
        long hourUnix = unix - (unix % 3600L);
        int secInHour = (int)(unix - hourUnix);

        if (!_index.TryGetValue(hourUnix, out var entry))
        {
            MessageBox.Show(this, Loc.F(Strings.Play_HourNotFound, dto),
                Strings.Play_HourNotFoundTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        SelectDay(entry.TaipeiTime.Date);
        await StartHourPreviewAsync(entry, secInHour);
    }

    private (long Start, long Stop, bool HasExactNext) ComputeHourReadWindow(HourEntry entry)
    {
        // 一般索引的資料區自 DataBase 起；但 .tsv 全碟掃描可能在 DataBase 以下找到實際封包，此時不可把起點拉回 DataBase，否則會讀不到。
        long floor = entry.Offset >= ICatchParser.DataBase ? ICatchParser.DataBase : 0;
        long start = Math.Max(floor, entry.Offset - 64L * ICatchParser.MiB);
        if (entry.EndOffset is long endOff && endOff > entry.Offset)
        {
            long stopBounded = Math.Min(endOff + 64L * ICatchParser.MiB, entry.Offset + 1088L * ICatchParser.MiB);
            return (start, stopBounded, true);
        }
        bool hasExactNext = _index.TryGetValue(entry.HourUnix + 3600, out var next) && next.Offset > entry.Offset;
        long nextOffset = hasExactNext
            ? Math.Min(next!.Offset, entry.Offset + 1024L * ICatchParser.MiB)
            : entry.Offset + 1024L * ICatchParser.MiB;
        return (start, nextOffset + 64L * ICatchParser.MiB, hasExactNext);
    }

    private async Task SeekToSecondAsync(int secInHour)
    {
        if (_selectedHour is not long hourUnix || !_index.TryGetValue(hourUnix, out var entry)) return;
        int clamped = Math.Clamp(secInHour, 0, 3599);
        if (IsMp4FolderMode && _streamCts is not null && _mp4ActiveFiles.Values.Any(f => f.IsFull))
        {
            _playPositionSec = clamped;
            _seekBar.Value = clamped;
            _lblClock.Text = FormatClockText(hourUnix, clamped);
            SetDtpJumpValue(entry.TaipeiTime.AddSeconds(clamped).DateTime);
            foreach (var tile in _tiles.Values)
            {
                if (tile.Media is not null && _mp4ActiveFiles.TryGetValue(tile.Camera, out var mf) && mf.IsFull)
                    tile.Player.Time = clamped * 1000L;
            }
            return;
        }
        await StartHourPreviewAsync(entry, clamped);
    }
}
