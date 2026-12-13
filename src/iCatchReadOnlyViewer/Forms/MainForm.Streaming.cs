using System.ComponentModel;

namespace iCatchReadOnlyViewer;

// 防止 Visual Studio 將此 partial 檔當成表單開啟設計工具（設計工具只會處理檔案中的第一個型別）。
[DesignerCategory("")]
internal static class MainFormStreamingDesignerGuard;

// 串流解析、節奏控制與餵送 LibVLC
public sealed partial class MainForm
{
    private async Task StartHourPreviewAsync(HourEntry entry, int targetSecond = 0, (int Cam, StreamProfile Profile, long EndUs)? profileOverride = null)
    {
        if (IsBusyIo || _isClosing || IsDisposed) return;
        if (IsMp4FolderMode)
        {
            await StartMp4HourPreviewAsync(entry, targetSecond);
            return;
        }
        if (_source is null)
        {
            MessageBox.Show(this,
                Strings.Stream_NoSource,
                Strings.Stream_NoSourceTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        int myGen = Interlocked.Increment(ref _streamGeneration);
        await StopAudioReplayAsync();
        await StopStreamAsync();
        if (myGen != Volatile.Read(ref _streamGeneration) || _isClosing || IsDisposed)
            return;
        if (profileOverride is var (ovCam, ovProfile, ovEndUs) && _tiles.TryGetValue(ovCam, out var ovTile))
        {
            lock (ovTile.DiscoveredProfiles)
            {
                if (!ovTile.DiscoveredProfiles.Contains(ovProfile))
                    ovTile.DiscoveredProfiles.Add(ovProfile);
            }
            ovTile.ManualProfile = ovProfile;
            ovTile.EventProfileUntilUs = ovEndUs > 0 ? ovEndUs + 1_000_000L : 0;
            RefreshTileProfileSelector(ovTile);
        }
        _selectedHour = entry.HourUnix;
        HighlightHourButtons();
        _hasStartedPlaying = false;
        if (_cachedHourUnix == entry.HourUnix && _cachedComplete && _cachedPackets.Count > 0)
        {
            UpdateHourSpanFromPackets(entry.HourUnix, _cachedPackets);
        }
        else
        {
            _eventsList.Items.Clear();
            _hourMinSec = 0;
            _hourMaxSec = -1;
            _seekBar.Minimum = 0;
            _seekBar.Maximum = 3599;
        }
        targetSecond = Math.Clamp(targetSecond, _seekBar.Minimum, _seekBar.Maximum);
        _playStartSecond = targetSecond;
        _playPositionSec = targetSecond;
        _lastClockTickMs = Environment.TickCount64;
        _activePlayRate = _playbackRate;
        Interlocked.Exchange(ref _paceResetRequested, 0);
        _estimatedKfRates.Clear();
        _seekBar.Value = targetSecond;
        _lblClock.Text = FormatClockText(entry.HourUnix, targetSecond);
        SetDtpJumpValue(entry.TaipeiTime.AddSeconds(targetSecond).DateTime);
        _btnExport.Enabled = true;
        _btnStop.Enabled = true;
        _btnPauseResume.Enabled = true;
        _seekBar.Enabled = true;
        _clockTimer.Start();

        var cts = new CancellationTokenSource();
        _streamCts = cts;
        var ct = cts.Token;
        RefreshControlStates();

        bool reachedHourEnd = false;
        bool downloadDone = false;
        var cacheBuilder = new List<VideoPacket>();
        var audioBuilder = new List<AudioPacket>();
        try
        {
            // Fast path: if this hour is already cached in RAM, seek/replay instantly without SSH!
            if (_cachedHourUnix == entry.HourUnix && _cachedComplete && _cachedPackets.Count > 0)
            {
                var cached = _cachedPackets;
                var cachedAudio = _cachedAudioPackets;
                _lblStatus.Text = profileOverride is var (ovC, ovP, _)
                    ? Loc.F(Strings.Stream_PlayingEvent, ovC, entry.TaipeiTime.AddSeconds(targetSecond), ovP.Label)
                    : Loc.F(Strings.Stream_SeekCached, entry.TaipeiTime.AddSeconds(targetSecond));
                var replayTask = Task.Run(() =>
                {
                    int fed = 0;
                    // Find the last keyframe <= targetSecond for each camera so playback starts cleanly right at targetSecond
                    var prefByCam = _tiles.ToDictionary(kv => kv.Key, kv => SelectPreferredProfile(kv.Value));
                    var startIdxByCam = new Dictionary<int, int>();
                    var fallbackIdxByCam = new Dictionary<int, int>();
                    for (int idx = 0; idx < cached.Count; idx++)
                    {
                        var p = cached[idx];
                        int sec = (int)(p.Us / 1_000_000L - entry.HourUnix);
                        if (sec > targetSecond) break;
                        if (!ICatchParser.IsKeyFramePacket(p)) continue;
                        fallbackIdxByCam[p.Camera] = idx;
                        if (prefByCam.TryGetValue(p.Camera, out var pref) && pref is not null)
                        {
                            if (p.Codec == pref.Codec && p.Width == pref.Width && p.Height == pref.Height && p.Fps == pref.Fps)
                                startIdxByCam[p.Camera] = idx;
                        }
                        else
                        {
                            startIdxByCam[p.Camera] = idx;
                        }
                    }
                    foreach (var (cam, fbIdx) in fallbackIdxByCam)
                    {
                        if (!startIdxByCam.ContainsKey(cam))
                            startIdxByCam[cam] = fbIdx;
                    }
                    foreach (var (cam, camStartIdx) in startIdxByCam)
                    {
                        prefByCam.TryGetValue(cam, out var pref);
                        _estimatedKfRates[cam] = EstimateKeyframeRateHz(cached, cam, pref, camStartIdx);
                    }
                    int minStart = startIdxByCam.Count > 0 ? startIdxByCam.Values.Min() : 0;
                    long targetUs = entry.HourUnix * 1_000_000L + targetSecond * 1_000_000L;
                    long paceBaseUs = targetUs;
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    long prevPktUs = 0;
                    int audioIdx = 0;
                    while (audioIdx < cachedAudio.Count && cachedAudio[audioIdx].Us < targetUs) audioIdx++;

                    for (int idx = minStart; idx < cached.Count; idx++)
                    {
                        ct.ThrowIfCancellationRequested();
                        var p = cached[idx];
                        if (startIdxByCam.TryGetValue(p.Camera, out int camStart) && idx < camStart) continue;
                        if (IsTrickPlayRate(_activePlayRate) && !ICatchParser.IsTrickPlayPacket(p)) continue;

                        WaitForPacketPace(p.Us, p.Camera, targetUs, ref paceBaseUs, ref prevPktUs, sw, ct);
                        FeedVideoPacket(p, entry.HourUnix, 0, ref fed, ct);

                        if (_activePlayRate == 1.0f && _selectedAudioCam is not null)
                        {
                            while (audioIdx < cachedAudio.Count && cachedAudio[audioIdx].Us <= p.Us + 250_000L)
                            {
                                ct.ThrowIfCancellationRequested();
                                FeedAudioPacket(cachedAudio[audioIdx++], entry.HourUnix, targetSecond, ct);
                            }
                        }
                    }
                }, ct);
                _streamConsumerTask = replayTask;
                await replayTask;
                foreach (var tile in _tiles.Values)
                {
                    lock (tile.StreamLock)
                        tile.Stream?.Finish();
                }
                lock (_audioLock) _audioStream?.Finish();
                if (myGen == Volatile.Read(ref _streamGeneration) && !_isClosing && !IsDisposed)
                    _lblStatus.Text = Loc.F(Strings.Stream_PlayingCached, entry.TaipeiTime.AddSeconds(targetSecond));
                return;
            }

            _cachedHourUnix = entry.HourUnix;
            _cachedComplete = false;
            _cachedPackets = [];
            _cachedAudioPackets = [];
            cacheBuilder = new List<VideoPacket>(3600 * 60);
            audioBuilder = new List<AudioPacket>();
            Interlocked.Exchange(ref _hourCacheBytes, 0);

            var (start, stop, hasExactNext) = ComputeHourReadWindow(entry);

            _lblStatus.Text = Loc.F(Strings.Stream_StreamingWindow, entry.TaipeiTime.AddSeconds(targetSecond), (stop - start) / ICatchParser.MiB);

            long totalMiB = (stop - start) / ICatchParser.MiB;
            int videoCount = 0;
            using var downloadCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            var dlCt = downloadCts.Token;

            var consumerTask = Task.Run(() =>
            {
                try
                {
                    int vIdx = 0;
                    int aIdx = 0;
                    int fed = 0;
                    int minSec = Math.Max(0, targetSecond - 3);
                    long targetUs = entry.HourUnix * 1_000_000L + targetSecond * 1_000_000L;
                    long paceBaseUs = targetUs;
                    long prevPktUs = 0;
                    var sw = System.Diagnostics.Stopwatch.StartNew();

                    while (!ct.IsCancellationRequested)
                    {
                        VideoPacket? pkt = null;
                        lock (cacheBuilder)
                        {
                            if (vIdx < cacheBuilder.Count)
                                pkt = cacheBuilder[vIdx++];
                        }

                        if (pkt is null)
                        {
                            if (Volatile.Read(ref downloadDone)) break;
                            Thread.Sleep(20);
                            continue;
                        }

                        if ((int)(pkt.Us / 1_000_000L - entry.HourUnix) < minSec)
                            continue;
                        if (IsTrickPlayRate(_activePlayRate) && !ICatchParser.IsTrickPlayPacket(pkt))
                            continue;

                        WaitForPacketPace(pkt.Us, pkt.Camera, targetUs, ref paceBaseUs, ref prevPktUs, sw, ct);
                        FeedVideoPacket(pkt, entry.HourUnix, minSec, ref fed, ct);

                        if (_activePlayRate == 1.0f && _selectedAudioCam is not null)
                        {
                            while (true)
                            {
                                AudioPacket? ap = null;
                                lock (cacheBuilder)
                                {
                                    if (aIdx < audioBuilder.Count && audioBuilder[aIdx].Us <= pkt.Us + 250_000L)
                                        ap = audioBuilder[aIdx++];
                                }
                                if (ap is null) break;
                                ct.ThrowIfCancellationRequested();
                                FeedAudioPacket(ap, entry.HourUnix, minSec, ct);
                            }
                        }
                        else
                        {
                            lock (cacheBuilder)
                            {
                                while (aIdx < audioBuilder.Count && audioBuilder[aIdx].Us < pkt.Us - 250_000L)
                                    aIdx++;
                            }
                        }
                    }

                    if (!ct.IsCancellationRequested)
                    {
                        foreach (var tile in _tiles.Values)
                        {
                            lock (tile.StreamLock)
                                tile.Stream?.Finish();
                        }
                        lock (_audioLock) _audioStream?.Finish();
                    }
                }
                catch (OperationCanceledException) { }
            }, ct);
            _streamConsumerTask = consumerTask;

            var downloadTask = Task.Run(async () =>
            {
                const int chunkSize = 16 * ICatchParser.MiB;
                const int lookahead = 8 * ICatchParser.MiB;
                var ring = new MemoryStream(chunkSize + lookahead);
                long receivedBytes = 0;
                long lastReportMiB = 0;

                await _source.StreamRangeAsync(start, stop, async (buf, len) =>
                {
                    await ring.WriteAsync(buf.AsMemory(0, len), dlCt);
                    receivedBytes += len;
                    long curMiB = receivedBytes / ICatchParser.MiB;
                    if (curMiB - lastReportMiB >= 16)
                    {
                        lastReportMiB = curMiB;
                        SafeBeginInvoke(() =>
                        {
                            if (!dlCt.IsCancellationRequested)
                            {
                                int cnt;
                                lock (cacheBuilder) cnt = cacheBuilder.Count;
                                _lblStatus.Text = Loc.F(Strings.Stream_StreamingProgress, entry.TaipeiTime, curMiB, totalMiB, cnt);
                            }
                        });
                    }

                    while (ring.Length >= chunkSize + lookahead)
                    {
                        var all = ring.GetBuffer();
                        int totalLen = (int)ring.Length;
                        int before;
                        lock (cacheBuilder) before = cacheBuilder.Count;
                        ProcessOwnedChunk(all.AsSpan(0, totalLen), chunkSize, entry.HourUnix, cacheBuilder, audioBuilder, ref videoCount);

                        int remain = totalLen - chunkSize;
                        Buffer.BlockCopy(all, chunkSize, all, 0, remain);
                        ring.SetLength(remain);

                        int after;
                        long lastUs = 0;
                        lock (cacheBuilder)
                        {
                            after = cacheBuilder.Count;
                            if (after > 0) lastUs = cacheBuilder[^1].Us;
                        }
                        if (!hasExactNext && before > 0 && after == before &&
                            lastUs / 1_000_000L >= entry.HourUnix + 3595)
                        {
                            reachedHourEnd = true;
                            downloadCts.Cancel();
                            break;
                        }
                    }
                }, dlCt);

                if (!dlCt.IsCancellationRequested && ring.Length > 0)
                {
                    var tail = ring.GetBuffer().AsSpan(0, (int)ring.Length);
                    ProcessOwnedChunk(tail, tail.Length, entry.HourUnix, cacheBuilder, audioBuilder, ref videoCount);
                }
            }, dlCt);
            _streamDownloadTask = downloadTask;
            await downloadTask;

            Volatile.Write(ref downloadDone, true);
            CompleteHourCache(entry, cacheBuilder, audioBuilder);
            RefreshControlStates();
            await consumerTask;
        }
        catch (OperationCanceledException) when (reachedHourEnd)
        {
            Volatile.Write(ref downloadDone, true);
            CompleteHourCache(entry, cacheBuilder, audioBuilder);
            RefreshControlStates();
            if (_streamConsumerTask is { } ctTask)
            {
                try { await ctTask; } catch (OperationCanceledException) { }
            }
        }
        catch (OperationCanceledException)
        {
            if (myGen == Volatile.Read(ref _streamGeneration) && !_isClosing && !IsDisposed)
            {
                StopStream();
                _lblStatus.Text = Strings.Stream_Stopped;
            }
        }
        catch (Exception ex)
        {
            if (myGen == Volatile.Read(ref _streamGeneration) && !_isClosing && !IsDisposed)
            {
                StopStream();
                if (!_cachedComplete) ResetPlaybackClockAndSeekBar();
                _lblStatus.Text = Loc.F(Strings.Stream_Error, ex.Message);
            }
        }
    }

    private void CompleteHourCache(HourEntry entry, List<VideoPacket> cacheBuilder, List<AudioPacket> audioBuilder)
    {
        _cachedPackets = cacheBuilder;
        _cachedAudioPackets = audioBuilder;
        _cachedComplete = true;
        UpdateHourSpanFromPackets(entry.HourUnix, cacheBuilder);
        int curSec = Math.Clamp((int)_playPositionSec, _seekBar.Minimum, _seekBar.Maximum);
        _lblClock.Text = FormatClockText(entry.HourUnix, curSec);
        _lblStatus.Text = Loc.F(Strings.Stream_Done, entry.TaipeiTime, cacheBuilder.Count, audioBuilder.Count);
        DumpHourSegmentsReport(entry, cacheBuilder);
    }

    private void DumpHourSegmentsReport(HourEntry entry, List<VideoPacket> packets)
    {
        if (packets.Count == 0) return;

        ObserveBackground(Task.Run(() =>
        {
            const long GapThresholdUs = 3_000_000L;
            var rows = new List<object>();
            var eventItems = new List<HourEventSegment>();

            foreach (var g in packets
                .GroupBy(p => (p.Camera, p.Codec, p.Width, p.Height, p.Fps))
                .OrderBy(g => g.Key.Camera)
                .ThenByDescending(g => g.Key.Width * g.Key.Height)
                .ThenByDescending(g => g.Key.Fps))
            {
                var ordered = g.OrderBy(p => p.Us).ToList();
                var segments = new List<(long StartUs, long EndUs, int Frames)>();

                long segStart = ordered[0].Us;
                long segEnd = segStart;
                int frames = 1;

                for (int i = 1; i < ordered.Count; i++)
                {
                    long us = ordered[i].Us;
                    if (us - segEnd > GapThresholdUs)
                    {
                        segments.Add((segStart, segEnd, frames));
                        segStart = us;
                        segEnd = us;
                        frames = 1;
                    }
                    else
                    {
                        segEnd = us;
                        frames++;
                    }
                }
                segments.Add((segStart, segEnd, frames));

                for (int i = 0; i < segments.Count; i++)
                {
                    var (sUs, eUs, cnt) = segments[i];
                    double durSec = Math.Max(0, (eUs - sUs) / 1_000_000.0);
                    bool isContinuous = segments.Count == 1 && durSec >= 3000.0;
                    string kind = isContinuous ? "連續錄影" : "事件 / 間斷片段";
                    var startLocal = DateTimeOffset.FromUnixTimeSeconds(sUs / 1_000_000L).ToOffset(ICatchParser.TaipeiOffset);
                    var endLocal = DateTimeOffset.FromUnixTimeSeconds(eUs / 1_000_000L).ToOffset(ICatchParser.TaipeiOffset);

                    if (!isContinuous)
                    {
                        int startSec = (int)Math.Clamp(sUs / 1_000_000L - entry.HourUnix, 0, 3599);
                        eventItems.Add(new HourEventSegment(g.Key.Camera, g.Key.Codec, g.Key.Width, g.Key.Height, g.Key.Fps, sUs, eUs, startSec, cnt));
                    }

                    rows.Add(new
                    {
                        Hour = $"{entry.TaipeiTime:yyyy-MM-dd HH:00}",
                        Camera = $"CAM {g.Key.Camera:D2}",
                        Stream = $"{g.Key.Codec} {g.Key.Width}x{g.Key.Height}@{g.Key.Fps}",
                        Segment = $"{i + 1}/{segments.Count}",
                        Type = kind,
                        Start = startLocal.ToString("HH:mm:ss"),
                        End = endLocal.ToString("HH:mm:ss"),
                        Duration = $"{durSec:F1}s",
                        Frames = cnt
                    });
                }
            }

            var filteredEvents = (eventItems.Any(e => e.Fps > 5)
                    ? eventItems.Where(e => e.Fps > 5)
                    : eventItems)
                .OrderBy(e => e.StartUs)
                .ThenBy(e => e.Camera)
                .ToList();
            SafeBeginInvoke(() => PopulateHourEventsList(entry.HourUnix, filteredEvents));

            if (rows.Count > 0)
                SafeBeginInvoke(() => rows.Dump($"6. 串流與事件片段分類 ({entry.TaipeiTime:yyyy-MM-dd HH:00})"));
        }));
    }

    /// <summary>單一小時快取的上限，避免多路 5MP 串流把記憶體吃光（OOM）。</summary>
    private const long MaxHourCacheBytes = 3L * 1024 * ICatchParser.MiB;
    private long _hourCacheBytes;

    private void ProcessOwnedChunk(ReadOnlySpan<byte> data, int owned, long hourUnix, List<VideoPacket> cacheBuilder, List<AudioPacket> audioBuilder, ref int videoCount)
    {
        int count = videoCount;
        ICatchParser.ParseWindow(data, owned, hourUnix, record =>
        {
            switch (record)
            {
                case VideoPacket v:
                    if (Interlocked.Add(ref _hourCacheBytes, v.Payload.Length) > MaxHourCacheBytes)
                        throw new InvalidOperationException(Loc.F(Strings.Stream_CacheLimit, MaxHourCacheBytes / ICatchParser.MiB / 1024));
                    lock (cacheBuilder) cacheBuilder.Add(v);
                    count++;
                    break;

                case AudioPacket a:
                    Interlocked.Add(ref _hourCacheBytes, a.Payload.Length);
                    lock (cacheBuilder) audioBuilder.Add(a);
                    if (a.Camera >= 1)
                        EnsureAudioOption(a.Camera);
                    break;

                case UnknownPacket:
                    break;
            }
        });
        videoCount = count;
    }

    private void WaitForPacketPace(long pktUs, int camera, long targetUs, ref long paceBaseUs, ref long prevPktUs, System.Diagnostics.Stopwatch sw, CancellationToken ct)
    {
        WaitForPace(pktUs, () =>
        {
            int soloCam = _soloZoomCam;
            if (_soloZoomEnabled && soloCam > 0 && soloCam != camera)
                return 0;
            return _tiles.TryGetValue(camera, out var camTile) && camTile.Player.IsPlaying
                ? camTile.Stream?.LastReadUs ?? 0
                : 0;
        }, targetUs, ref paceBaseUs, ref prevPktUs, sw, ct);
    }

    private void WaitForPace(long pktUs, Func<long> getLastReadUs, long targetUs, ref long paceBaseUs, ref long prevPktUs, System.Diagnostics.Stopwatch sw, CancellationToken ct)
    {
        if (pktUs <= targetUs) return;

        float rate = _activePlayRate;
        long gapThresholdUs = IsTrickPlayRate(rate) ? 15_000_000L : 5_000_000L;
        long refUs = prevPktUs > 0 ? prevPktUs : targetUs;
        if (Interlocked.Exchange(ref _paceResetRequested, 0) != 0 || pktUs - refUs > gapThresholdUs)
        {
            paceBaseUs = pktUs;
            sw.Restart();
        }
        prevPktUs = pktUs;

        const long StallTimeoutMs = 3_000;
        long lastCamReadUs = 0;
        long lastAdvanceMs = Environment.TickCount64;

        while (true)
        {
            ct.ThrowIfCancellationRequested();
            if (Interlocked.Exchange(ref _paceResetRequested, 0) != 0)
            {
                paceBaseUs = pktUs;
                sw.Restart();
                break;
            }
            if (_isPaused)
            {
                sw.Stop();
                lastAdvanceMs = Environment.TickCount64;
                Thread.Sleep(50);
                continue;
            }
            if (!sw.IsRunning) sw.Start();

            float curRate = _activePlayRate;
            double mediaAheadSec = (pktUs - paceBaseUs) / 1_000_000.0 - sw.Elapsed.TotalSeconds * curRate;
            long camReadUs = getLastReadUs();
            if (camReadUs != lastCamReadUs)
            {
                lastCamReadUs = camReadUs;
                lastAdvanceMs = Environment.TickCount64;
            }
            long maxAheadUs = IsTrickPlayRate(curRate)
                ? Math.Max(2_000_000L, (long)(1_500_000L * curRate))
                : Math.Max(1_000_000L, (long)(1_000_000L * curRate));
            bool bufferFull = camReadUs > 0 && (pktUs - camReadUs) > maxAheadUs && (Environment.TickCount64 - lastAdvanceMs) < StallTimeoutMs;
            double aheadMarginSec = 0.25 * Math.Max(1.0, curRate);
            if (mediaAheadSec <= aheadMarginSec && !bufferFull) break;
            Thread.Sleep(15);
        }
    }

    private void FeedVideoPacket(VideoPacket v, long hourUnix, int minSec, ref int fedCount, CancellationToken ct)
    {
        if (v.Camera < 1 || ct.IsCancellationRequested) return;
        int secInHour = (int)(v.Us / 1_000_000L - hourUnix);
        if (secInHour < minSec) return;
        var tile = EnsureCameraTile(v.Camera);
        if (tile is null) return;

        var profile = new StreamProfile(v.Codec, v.Width, v.Height, v.Fps);
        bool addedProfile = false;
        bool expiredEventLock = tile.EventProfileUntilUs > 0 && v.Us > tile.EventProfileUntilUs;
        StreamProfile? preferred;
        lock (tile.DiscoveredProfiles)
        {
            if (expiredEventLock)
            {
                tile.EventProfileUntilUs = 0;
                tile.ManualProfile = null;
            }
            if (!tile.DiscoveredProfiles.Contains(profile))
            {
                tile.DiscoveredProfiles.Add(profile);
                addedProfile = true;
            }
            preferred = SelectPreferredProfile(tile);
        }
        if (addedProfile || expiredEventLock)
        {
            SafeBeginInvoke(() =>
            {
                RefreshTileProfileSelector(tile);
                if (expiredEventLock)
                    _lblStatus.Text = Loc.F(Strings.Stream_EventFinished, tile.Camera);
            });
        }

        int soloCam = _soloZoomCam;
        if (_soloZoomEnabled && soloCam > 0 && soloCam != v.Camera)
            return;

        if (IsTrickPlayRate(_activePlayRate) && !ICatchParser.IsTrickPlayPacket(v))
            return;

        LiveMediaStream? oldStreamToDispose = null;
        lock (tile.StreamLock)
        {
            if (ct.IsCancellationRequested || _isClosing || IsDisposed) return;

            if (tile.ActiveProfile is null && preferred is not null && preferred != profile)
                return;
            if (tile.ActiveProfile is not null && tile.ActiveProfile != profile)
            {
                if (preferred != profile) return;
                oldStreamToDispose = tile.Stream;
                tile.Stream = null;
                tile.HasKeyFrame = false;
                oldStreamToDispose?.Finish();
            }

            if (tile.KeyframeRateHz <= 0 && _estimatedKfRates.TryGetValue(v.Camera, out double estHz))
                tile.KeyframeRateHz = estHz;

            if (ICatchParser.IsKeyFramePacket(v))
            {
                tile.HasKeyFrame = true;
                if (tile.LastKeyframeUs > 0)
                {
                    long deltaUs = v.Us - tile.LastKeyframeUs;
                    if (deltaUs is >= 100_000L and <= 30_000_000L)
                    {
                        double instHz = 1_000_000.0 / deltaUs;
                        tile.KeyframeRateHz = tile.KeyframeRateHz <= 0
                            ? instHz
                            : tile.KeyframeRateHz * 0.7 + instHz * 0.3;
                    }
                }
                tile.LastKeyframeUs = v.Us;
            }
            if (tile.HasKeyFrame)
            {
                if (tile.Stream is null)
                {
                    tile.ActiveCodec = v.Codec;
                    tile.ActiveProfile = profile;
                    tile.Fps = v.Fps;
                    var stream = new LiveMediaStream();
                    tile.Stream = stream;
                    SafeBeginInvoke(() => StartTilePlayback(tile, stream, v, ct));
                }

                tile.Stream.Enqueue(v.Us, v.Payload, ct);
                fedCount++;
            }
        }

        if (oldStreamToDispose is not null)
        {
            bool scheduled = SafeBeginInvoke(() => oldStreamToDispose.Dispose());
            if (!scheduled)
                oldStreamToDispose.Dispose();
        }
    }

    private void RefreshTileProfileSelector(CameraTile tile)
    {
        if (IsDisposed || tile.ProfileSelector.DroppedDown) return;
        List<StreamProfile> snapshot;
        lock (tile.DiscoveredProfiles)
        {
            snapshot = [.. tile.DiscoveredProfiles.OrderByDescending(p => p.PixelArea).ThenBy(p => p.Codec)];
        }
        bool itemsChanged = tile.ProfileSelector.Items.Count != snapshot.Count;
        if (!itemsChanged)
        {
            for (int i = 0; i < snapshot.Count; i++)
            {
                if (!Equals(tile.ProfileSelector.Items[i], snapshot[i]))
                {
                    itemsChanged = true;
                    break;
                }
            }
        }
        tile.SuppressProfileEvent = true;
        try
        {
            if (itemsChanged)
            {
                tile.ProfileSelector.Items.Clear();
                foreach (var sp in snapshot)
                    tile.ProfileSelector.Items.Add(sp);
            }
            var active = tile.ActiveProfile ?? SelectPreferredProfile(tile);
            if (active is not null && !Equals(tile.ProfileSelector.SelectedItem, active))
                tile.ProfileSelector.SelectedItem = active;
            bool shouldShow = snapshot.Count > 1;
            if (tile.ProfileSelector.Visible != shouldShow)
                tile.ProfileSelector.Visible = shouldShow;
            bool isEventActive = tile.EventProfileUntilUs > 0;
            string desiredTitle = isEventActive ? Loc.F(Strings.Tile_TitleEvent, tile.Camera) : $"CAM {tile.Camera:D2}";
            if (tile.Title.Text != desiredTitle)
                tile.Title.Text = desiredTitle;
            var palette = ThemeManager.GetPalette(_settings.ThemeMode);
            tile.Title.ForeColor = isEventActive ? palette.WarningFore : palette.TileHeaderFore;
        }
        finally
        {
            tile.SuppressProfileEvent = false;
        }
    }

    /// <summary>
    /// 不等待的背景工作：若失敗，把訊息顯示在狀態列，而不是讓例外成為未觀察到的 Task 例外而被靜默吞掉。
    /// </summary>
    private void ObserveBackground(Task task) =>
        task.ContinueWith(t =>
        {
            if (t.Exception?.GetBaseException() is { } ex and not OperationCanceledException)
                SafeBeginInvoke(() => _lblStatus.Text = ex.Message);
        }, CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);

    private bool SafeBeginInvoke(Action action)
    {
        if (!_isClosing && !IsDisposed && IsHandleCreated)
        {
            try
            {
                BeginInvoke(() =>
                {
                    if (!_isClosing && !IsDisposed)
                        action();
                });
                return true;
            }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
        }
        return false;
    }

    private void StartTilePlayback(CameraTile tile, LiveMediaStream stream, VideoPacket firstFrame, CancellationToken ct)
    {
        if (_isClosing || IsDisposed || ct.IsCancellationRequested || tile.Stream != stream) return;
        tile.Player.Stop();
        tile.Media?.Dispose();
        tile.Input?.Dispose();
        tile.Title.Text = tile.ProfileSelector.Visible
            ? $"CAM {tile.Camera:D2}"
            : $"CAM {tile.Camera:D2} · {firstFrame.Codec.ToString().ToUpperInvariant()} {firstFrame.Width}x{firstFrame.Height}@{firstFrame.Fps}fps";
        if (tile.ProfileSelector.Visible)
            RefreshTileProfileSelector(tile);
        tile.EmptyLabel.Visible = false;
        tile.View.Visible = true;
        tile.Input = new StreamMediaInput(stream);
        tile.Media = new Media(_libVlc, tile.Input);
        float rate = _activePlayRate;
        bool trickPlay = IsTrickPlayRate(rate);
        double effectiveFps = trickPlay
            ? Math.Clamp((tile.KeyframeRateHz > 0 ? tile.KeyframeRateHz : 1.0) * rate, 0.5, 60.0)
            : Math.Clamp(firstFrame.Fps * rate, 1.0, 240.0);
        string fpsStr = effectiveFps.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        tile.Media.AddOption(firstFrame.Codec == VideoCodec.Hevc ? ":demux=hevc" : ":demux=h264");
        tile.Media.AddOption(firstFrame.Codec == VideoCodec.Hevc ? $":hevc-fps={fpsStr}" : $":h264-fps={fpsStr}");
        tile.Media.AddOption(":file-caching=0");
        tile.Media.AddOption(":network-caching=150");
        tile.Media.AddOption(":avcodec-hw=any");
        if (trickPlay)
            tile.Media.AddOption(":avcodec-fast");
        tile.Player.Play(tile.Media);
    }

    private void FeedAudioPacket(AudioPacket a, long hourUnix, int minSec, CancellationToken ct)
    {
        if (_activePlayRate != 1.0f || _selectedAudioCam is not int cam || a.Camera != cam) return;
        int secInHour = (int)(a.Us / 1_000_000L - hourUnix);
        if (secInHour < minSec) return;

        int sampleRate = 8000;
        short channels = 1, bitsPerSample = 16;
        byte[] payloadToEnqueue;
        if (a.Codec == AudioCodec.WavePcm)
        {
            if (!TryParseWavePcm(a.Payload, out sampleRate, out channels, out bitsPerSample, out var pcmSpan))
                return;
            payloadToEnqueue = pcmSpan.ToArray();
        }
        else
        {
            payloadToEnqueue = a.Payload;
        }

        LiveMediaStream? stream;
        lock (_audioLock)
        {
            if (ct.IsCancellationRequested) return;
            if (_audioStream is null)
            {
                _activeAudioCodec = a.Codec;
                stream = new LiveMediaStream();
                _audioStream = stream;
                if (a.Codec == AudioCodec.WavePcm)
                    stream.Enqueue(BuildStreamingWavHeader(sampleRate, channels, bitsPerSample), ct);
                SafeBeginInvoke(() => StartAudioPlayback(stream, a.Codec, ct));
            }
            else if (_activeAudioCodec != a.Codec)
            {
                return;
            }
            else
            {
                stream = _audioStream;
            }
        }

        stream.Enqueue(a.Us, payloadToEnqueue, ct);
    }

    private static bool TryParseWavePcm(ReadOnlySpan<byte> payload, out int sampleRate, out short channels, out short bitsPerSample, out ReadOnlySpan<byte> pcmData)
    {
        sampleRate = 0;
        channels = 0;
        bitsPerSample = 0;
        pcmData = default;
        if (payload.Length < 12 ||
            payload[0] != 'R' || payload[1] != 'I' || payload[2] != 'F' || payload[3] != 'F' ||
            payload[8] != 'W' || payload[9] != 'A' || payload[10] != 'V' || payload[11] != 'E')
            return false;

        bool hasFmt = false, hasData = false;
        int pos = 12;
        while (pos + 8 <= payload.Length)
        {
            uint chunkSize = BinaryPrimitives.ReadUInt32LittleEndian(payload.Slice(pos + 4, 4));
            int dataStart = pos + 8;
            if (payload[pos] == 'f' && payload[pos + 1] == 'm' && payload[pos + 2] == 't' && payload[pos + 3] == ' ' &&
                chunkSize >= 16 && dataStart + 16 <= payload.Length)
            {
                channels = BinaryPrimitives.ReadInt16LittleEndian(payload.Slice(dataStart + 2, 2));
                sampleRate = BinaryPrimitives.ReadInt32LittleEndian(payload.Slice(dataStart + 4, 4));
                bitsPerSample = BinaryPrimitives.ReadInt16LittleEndian(payload.Slice(dataStart + 14, 2));
                hasFmt = sampleRate > 0 && channels > 0 && bitsPerSample >= 8;
            }
            else if (payload[pos] == 'd' && payload[pos + 1] == 'a' && payload[pos + 2] == 't' && payload[pos + 3] == 'a')
            {
                int avail = (int)Math.Min(chunkSize, (uint)(payload.Length - dataStart));
                pcmData = payload.Slice(dataStart, avail);
                hasData = true;
                if (hasFmt) break;
            }
            long nextPos = (long)dataStart + chunkSize + (chunkSize & 1);
            if (nextPos > payload.Length || nextPos <= pos) break;
            pos = (int)nextPos;
        }
        return hasFmt && hasData;
    }

    private static byte[] BuildStreamingWavHeader(int sampleRate, short channels, short bitsPerSample)
    {
        var h = new byte[44];
        Encoding.ASCII.GetBytes("RIFF").CopyTo(h, 0);
        BinaryPrimitives.WriteUInt32LittleEndian(h.AsSpan(4, 4), 0x7FFFFFFF);
        Encoding.ASCII.GetBytes("WAVEfmt ").CopyTo(h, 8);
        BinaryPrimitives.WriteInt32LittleEndian(h.AsSpan(16, 4), 16);
        BinaryPrimitives.WriteInt16LittleEndian(h.AsSpan(20, 2), 1);
        BinaryPrimitives.WriteInt16LittleEndian(h.AsSpan(22, 2), channels);
        BinaryPrimitives.WriteInt32LittleEndian(h.AsSpan(24, 4), sampleRate);
        BinaryPrimitives.WriteInt32LittleEndian(h.AsSpan(28, 4), sampleRate * channels * (bitsPerSample / 8));
        BinaryPrimitives.WriteInt16LittleEndian(h.AsSpan(32, 2), (short)(channels * (bitsPerSample / 8)));
        BinaryPrimitives.WriteInt16LittleEndian(h.AsSpan(34, 2), bitsPerSample);
        Encoding.ASCII.GetBytes("data").CopyTo(h, 36);
        BinaryPrimitives.WriteUInt32LittleEndian(h.AsSpan(40, 4), 0x7FFFFFFF);
        return h;
    }

    private void StartAudioPlayback(LiveMediaStream stream, AudioCodec codec, CancellationToken ct)
    {
        if (IsDisposed || ct.IsCancellationRequested || _audioStream != stream) return;
        _audioPlayer.Stop();
        _audioMedia?.Dispose();
        _audioInput?.Dispose();
        _audioInput = new StreamMediaInput(stream);
        _audioMedia = new Media(_libVlc, _audioInput);
        _audioMedia.AddOption(codec == AudioCodec.WavePcm ? ":demux=wav" : ":demux=aac");
        _audioMedia.AddOption(":network-caching=150");
        _audioPlayer.Play(_audioMedia);
        if (_activePlayRate != 1.0f) _audioPlayer.SetRate(_activePlayRate);
        if (_isPaused) _audioPlayer.SetPause(true);
    }
}
