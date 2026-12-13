using System.ComponentModel;

namespace iCatchReadOnlyViewer;

// 防止 Visual Studio 將此 partial 檔當成表單開啟設計工具（設計工具只會處理檔案中的第一個型別）。
[DesignerCategory("")]
internal static class MainFormExportDesignerGuard;

// ffmpeg 匯出、磁碟空間檢查與音訊切片
public sealed partial class MainForm
{
    private sealed class ExportVideoSegment(string esPath, FileStream fs, long startUs)
    {
        public string EsPath { get; } = esPath;
        public FileStream? Fs { get; set; } = fs;
        public long StartUs { get; } = startUs;
        public long LastUs { get; set; } = startUs;
        public bool HasData { get; set; }
    }

    internal readonly record struct AudioChunkMeta(long Us, long Offset, int Length, int SampleRate, short Channels, short BitsPerSample, long DurationUs = 0);

    private sealed class AudioRawStream(string path, FileStream writeStream)
    {
        public string Path { get; } = path;
        public FileStream? WriteStream { get; set; } = writeStream;
        public FileStream? ReadStream { get; set; }
        public List<AudioChunkMeta> Chunks { get; } = [];
    }

    /// <summary>
    /// 為匯出檔挑選一個「尚不存在」的路徑，絕不覆蓋既有檔案（也避免失敗清理時誤刪使用者原有的檔案）。
    /// 先試 <c>name.mp4</c>，再試 <c>name_codec.mp4</c>，最後 <c>name[_codec]_2.mp4</c>、_3…。
    /// <paramref name="used"/> 記錄本次匯出已配發的路徑，避免同批工作互撞。
    /// </summary>
    internal static string UniqueOutputPath(string dir, string baseName, string? codecSuffix, ISet<string> used)
    {
        bool Take(string path) => !File.Exists(path) && used.Add(path);
        string p = Path.Combine(dir, baseName + ".mp4");
        if (Take(p)) return p;
        if (codecSuffix is not null)
        {
            p = Path.Combine(dir, $"{baseName}_{codecSuffix}.mp4");
            if (Take(p)) return p;
        }
        string stem = codecSuffix is null ? baseName : $"{baseName}_{codecSuffix}";
        for (int i = 2; ; i++)
        {
            p = Path.Combine(dir, $"{stem}_{i}.mp4");
            if (Take(p)) return p;
        }
    }

    // 解析 ADTS 標頭，回傳此 AAC 封包涵蓋的播放時間（微秒）；無法解析時回傳 0。
    internal static long AdtsDurationUs(ReadOnlySpan<byte> data)
    {
        int[] rates = [96000, 88200, 64000, 48000, 44100, 32000, 24000, 22050, 16000, 12000, 11025, 8000, 7350];
        int pos = 0, frames = 0, rate = 0;
        while (pos + 7 <= data.Length && data[pos] == 0xFF && (data[pos + 1] & 0xF6) == 0xF0)
        {
            int idx = (data[pos + 2] >> 2) & 0xF;
            int len = ((data[pos + 3] & 0x3) << 11) | (data[pos + 4] << 3) | (data[pos + 5] >> 5);
            if (idx >= rates.Length || len < 7) break;
            rate = rates[idx];
            frames++;
            pos += len;
        }
        return rate > 0 ? (long)(frames * 1024L * 1_000_000L / rate) : 0;
    }

    internal static List<AudioChunkMeta> SelectContiguousAudioRun(List<AudioChunkMeta> candidates, AudioCodec codec)
    {
        if (candidates.Count == 0) return [];
        var runs = new List<List<AudioChunkMeta>>();
        var current = new List<AudioChunkMeta> { candidates[0] };
        runs.Add(current);

        for (int i = 1; i < candidates.Count; i++)
        {
            var prev = candidates[i - 1];
            var cur = candidates[i];
            bool contiguous;
            if (codec == AudioCodec.WavePcm)
            {
                int bytesPerSec = prev.SampleRate * prev.Channels * (prev.BitsPerSample / 8);
                long expectedUs = bytesPerSec > 0
                    ? prev.Us + (long)Math.Round(prev.Length * 1_000_000.0 / bytesPerSec)
                    : cur.Us;
                contiguous = cur.SampleRate == prev.SampleRate
                    && cur.Channels == prev.Channels
                    && cur.BitsPerSample == prev.BitsPerSample
                    && Math.Abs(cur.Us - expectedUs) <= 100_000L;
            }
            else
            {
                // 相鄰時間戳接近，或下一封包接在上一封包的實際播放長度之後（每封包含多個畫格時）。
                contiguous = cur.Us >= prev.Us
                    && ((cur.Us - prev.Us) <= 500_000L
                        || (prev.DurationUs > 0 && Math.Abs(cur.Us - (prev.Us + prev.DurationUs)) <= 500_000L));
            }

            if (!contiguous)
            {
                current = new List<AudioChunkMeta>();
                runs.Add(current);
            }
            current.Add(cur);
        }

        return runs.OrderByDescending(r => r.Sum(c => (long)c.Length)).First();
    }

    private static string? SliceAudioSegmentToFile(
        AudioCodec codec,
        AudioRawStream raw,
        long segStartUs,
        long segEndUs,
        string slicePath,
        out long sliceStartUs)
    {
        sliceStartUs = 0;
        if (raw.ReadStream is null || raw.Chunks.Count == 0) return null;

        var candidates = raw.Chunks
            .Where(c => c.Us >= segStartUs - 200_000L && c.Us <= segEndUs + 200_000L)
            .OrderBy(c => c.Us)
            .ToList();
        if (candidates.Count == 0) return null;

        var run = SelectContiguousAudioRun(candidates, codec);
        if (run.Count == 0) return null;

        long totalBytes = run.Sum(c => (long)c.Length);
        if (totalBytes <= 0) return null;

        sliceStartUs = run[0].Us;
        using var outFs = new FileStream(slicePath, FileMode.Create, FileAccess.Write, FileShare.None, 65536);
        if (codec == AudioCodec.WavePcm)
        {
            var first = run[0];
            byte[] header = BuildStreamingWavHeader(first.SampleRate, first.Channels, first.BitsPerSample);
            uint dataSize = (uint)Math.Min(uint.MaxValue - 36, totalBytes);
            BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(4, 4), 36 + dataSize);
            BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(40, 4), dataSize);
            outFs.Write(header);
        }

        byte[] copyBuf = new byte[Math.Min(65536, (int)Math.Min(int.MaxValue, run.Max(c => c.Length)))];
        foreach (var chunk in run)
        {
            if (chunk.Length <= 0) continue;
            if (copyBuf.Length < chunk.Length)
                copyBuf = new byte[chunk.Length];
            raw.ReadStream.Position = chunk.Offset;
            raw.ReadStream.ReadExactly(copyBuf, 0, chunk.Length);
            outFs.Write(copyBuf, 0, chunk.Length);
        }

        return slicePath;
    }

    private async Task<(int ExportedVideos, int AudioTracks, IReadOnlyList<string> SkippedSegments)> ExportHourRangeCoreAsync(
        IDiskSource source,
        HourEntry entry,
        int startSec,
        int endSec,
        string outputDir,
        string ffmpeg,
        Action<string> onProgress,
        CancellationToken ct,
        bool fastCopy = false,
        Action<ExportJobStatus>? onStatus = null,
        (List<VideoPacket> Video, List<AudioPacket> Audio)? cachedPackets = null,
        bool includeAudio = true,
        bool includeLowFps = false)
    {
        const long GapThresholdUs = 3_000_000L;

        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(entry);
        Directory.CreateDirectory(outputDir);

        int maxUsagePct = Math.Clamp(_settings.MaxDiskUsagePercent, 10, 100);
        string tempRoot = Path.GetTempPath();
        EnsureDiskSpaceAvailable(outputDir, maxUsagePct);
        EnsureDiskSpaceAvailable(tempRoot, maxUsagePct);

        long hourUnix = entry.HourUnix;
        bool isFullHour = startSec == 0 && endSec >= 3599;
        string tempDir = Path.Combine(tempRoot, $"icatch-lp-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        var streamSegments = new Dictionary<(int Cam, VideoCodec Codec, int W, int H, int Fps), List<ExportVideoSegment>>();
        var audioRawStreams = new Dictionary<(int Cam, AudioCodec Codec), AudioRawStream>();
        long writtenSinceDiskCheck = 0;

        try
        {
            long minUs = (hourUnix + startSec) * 1_000_000L;
            long maxUs = (hourUnix + endSec + 1L) * 1_000_000L;

            void AcceptVideo(VideoPacket v)
            {
                if (v.Us >= maxUs || v.Us < minUs - 3_000_000L) return;
                var key = (v.Camera, v.Codec, v.Width, v.Height, v.Fps);
                if (!streamSegments.TryGetValue(key, out var segList))
                {
                    if (!ICatchParser.IsKeyFramePacket(v)) return;
                    segList = [];
                    streamSegments[key] = segList;
                }

                ExportVideoSegment? current = segList.Count > 0 ? segList[^1] : null;
                if (current is not null && current.Fs is not null && v.Us - current.LastUs > GapThresholdUs)
                {
                    current.Fs.Dispose();
                    current.Fs = null;
                }

                if (current is null || current.Fs is null)
                {
                    if (!ICatchParser.IsKeyFramePacket(v)) return;
                    string es = Path.Combine(tempDir, $"cam{v.Camera:D2}_{v.Codec}_{v.Width}x{v.Height}_{v.Fps}fps_seg{segList.Count + 1}.es");
                    current = new ExportVideoSegment(es, new FileStream(es, FileMode.Create, FileAccess.Write, FileShare.None, 65536), v.Us);
                    segList.Add(current);
                }

                current.Fs!.Write(v.Payload);
                if (v.Us > current.LastUs) current.LastUs = v.Us;
                current.HasData = true;
                writtenSinceDiskCheck += v.Payload.Length;
                if (writtenSinceDiskCheck >= 32L * ICatchParser.MiB)
                {
                    writtenSinceDiskCheck = 0;
                    EnsureDiskSpaceAvailable(outputDir, maxUsagePct);
                    EnsureDiskSpaceAvailable(tempDir, maxUsagePct);
                }
            }

            void AcceptAudio(AudioPacket a)
            {
                if (!includeAudio || a.Us < minUs - 3_200_000L || a.Us >= maxUs + 200_000L) return;
                var key = (a.Camera, a.Codec);
                if (!audioRawStreams.TryGetValue(key, out var raw))
                {
                    string rawPath = Path.Combine(tempDir, $"cam{a.Camera:D2}_{a.Codec}.raw");
                    raw = new AudioRawStream(rawPath, new FileStream(rawPath, FileMode.Create, FileAccess.Write, FileShare.None, 65536));
                    audioRawStreams[key] = raw;
                }

                if (a.Codec == AudioCodec.WavePcm)
                {
                    if (!TryParseWavePcm(a.Payload, out int sampleRate, out short channels, out short bitsPerSample, out var pcm))
                        return;
                    long offset = raw.WriteStream!.Position;
                    raw.WriteStream.Write(pcm);
                    raw.Chunks.Add(new AudioChunkMeta(a.Us, offset, pcm.Length, sampleRate, channels, bitsPerSample));
                    return;
                }

                long aacOffset = raw.WriteStream!.Position;
                raw.WriteStream.Write(a.Payload);
                raw.Chunks.Add(new AudioChunkMeta(a.Us, aacOffset, a.Payload.Length, 0, 0, 0, AdtsDurationUs(a.Payload)));
            }

            onStatus?.Invoke(ExportJobStatus.Streaming);
            onProgress(Strings.Export_Streaming);

            if (cachedPackets is { Video.Count: > 0 } cache)
            {
                await Task.Run(() =>
                {
                    foreach (var v in cache.Video)
                    {
                        ct.ThrowIfCancellationRequested();
                        AcceptVideo(v);
                    }
                    foreach (var a in cache.Audio)
                    {
                        ct.ThrowIfCancellationRequested();
                        AcceptAudio(a);
                    }
                }, ct);
            }
            else
            {
                var (start, stop, hasExactNext) = ComputeHourReadWindow(entry);

                await Task.Run(async () =>
                {
                    const int chunkSize = 16 * ICatchParser.MiB;
                    const int lookahead = 8 * ICatchParser.MiB;
                    var ring = new MemoryStream(chunkSize + lookahead);
                    long totalBytes = 0;
                    long nextReportBytes = 16L * ICatchParser.MiB;
                    int parsedVideoCount = 0;
                    long lastParsedVideoUs = 0;
                    bool reachedHourEnd = false;
                    using var streamCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                    var streamCt = streamCts.Token;

                    try
                    {
                        await source.StreamRangeAsync(start, stop, async (buf, len) =>
                        {
                            streamCt.ThrowIfCancellationRequested();
                            await ring.WriteAsync(buf.AsMemory(0, len), streamCt);
                            totalBytes += len;
                            if (totalBytes >= nextReportBytes)
                            {
                                onProgress(Loc.F(Strings.Export_StreamingMiB, totalBytes / ICatchParser.MiB));
                                nextReportBytes += 16L * ICatchParser.MiB;
                            }
                            while (ring.Length >= chunkSize + lookahead)
                            {
                                streamCt.ThrowIfCancellationRequested();
                                var all = ring.GetBuffer();
                                int totalLen = (int)ring.Length;
                                int before = parsedVideoCount;
                                ICatchParser.ParseWindow(all.AsSpan(0, totalLen), chunkSize, hourUnix, rec =>
                                {
                                    if (rec is VideoPacket v)
                                    {
                                        parsedVideoCount++;
                                        lastParsedVideoUs = v.Us;
                                        AcceptVideo(v);
                                    }
                                    else if (rec is AudioPacket a)
                                    {
                                        AcceptAudio(a);
                                    }
                                });
                                int remain = totalLen - chunkSize;
                                Buffer.BlockCopy(all, chunkSize, all, 0, remain);
                                ring.SetLength(remain);

                                if (!hasExactNext && before > 0 && parsedVideoCount == before &&
                                    lastParsedVideoUs / 1_000_000L >= hourUnix + 3595)
                                {
                                    reachedHourEnd = true;
                                    streamCts.Cancel();
                                    break;
                                }
                            }
                        }, streamCt);
                    }
                    catch (OperationCanceledException) when (reachedHourEnd && !ct.IsCancellationRequested)
                    {
                    }

                    ct.ThrowIfCancellationRequested();
                    if (ring.Length > 0)
                    {
                        var tail = ring.GetBuffer().AsSpan(0, (int)ring.Length);
                        ICatchParser.ParseWindow(tail, tail.Length, hourUnix, rec =>
                        {
                            if (rec is VideoPacket v) AcceptVideo(v);
                            else if (rec is AudioPacket a) AcceptAudio(a);
                        });
                    }
                }, ct);
            }

            foreach (var segList in streamSegments.Values)
            {
                foreach (var seg in segList)
                {
                    if (seg.Fs is not null)
                    {
                        await seg.Fs.DisposeAsync();
                        seg.Fs = null;
                    }
                }
            }
            foreach (var raw in audioRawStreams.Values)
            {
                if (raw.WriteStream is not null)
                {
                    await raw.WriteStream.DisposeAsync();
                    raw.WriteStream = null;
                }
                if (raw.Chunks.Count > 0 && File.Exists(raw.Path))
                {
                    raw.ReadStream = new FileStream(raw.Path, FileMode.Open, FileAccess.Read, FileShare.Read, 65536);
                }
            }

            ct.ThrowIfCancellationRequested();
            onStatus?.Invoke(ExportJobStatus.Muxing);

            var validProfiles = new List<((int Cam, VideoCodec Codec, int W, int H, int Fps) Key, List<ExportVideoSegment> Segments)>();
            foreach (var (key, segList) in streamSegments)
            {
                var nonEmpty = segList.Where(s => s.HasData && File.Exists(s.EsPath) && new FileInfo(s.EsPath).Length > 0).ToList();
                if (nonEmpty.Count > 0)
                    validProfiles.Add((key, nonEmpty));
            }

            var camsWithContinuousHighFps = validProfiles
                .Where(p => p.Key.Fps > 5 && p.Segments.Count == 1)
                .Select(p => p.Key.Cam)
                .ToHashSet();

            if (!includeLowFps)
            {
                validProfiles = validProfiles
                    .Where(p => !(p.Key.Fps <= 5 && camsWithContinuousHighFps.Contains(p.Key.Cam)))
                    .ToList();
            }

            int totalSegments = validProfiles.Sum(p => p.Segments.Count);
            int exported = 0;
            var skipped = new List<string>();
            string? lastFfmpegError = null;
            string? fullHoursDir = null;
            string? eventsDir = null;
            var usedEventPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var (key, segments) in validProfiles)
            {
                bool routeToFullHours = isFullHour && segments.Count == 1;
                string codecName = key.Codec == VideoCodec.Hevc ? "hevc" : "h264";

                for (int segIdx = 0; segIdx < segments.Count; segIdx++)
                {
                    var seg = segments[segIdx];
                    ct.ThrowIfCancellationRequested();
                    onProgress(Loc.F(Strings.Export_Muxing, key.Cam, exported + 1, totalSegments));

                    string outMp4;
                    if (routeToFullHours)
                    {
                        fullHoursDir ??= Directory.CreateDirectory(Path.Combine(outputDir, "FullHours")).FullName;
                        outMp4 = UniqueOutputPath(fullHoursDir,
                            $"{entry.TaipeiTime.ToString("yyyy-MM-dd_HH00", System.Globalization.CultureInfo.InvariantCulture)}_cam{key.Cam:D2}_{codecName}_{key.W}x{key.H}coded_{key.Fps}fps",
                            null, usedEventPaths);
                    }
                    else
                    {
                        eventsDir ??= Directory.CreateDirectory(Path.Combine(outputDir, "Events")).FullName;
                        var segTaipei = DateTimeOffset.FromUnixTimeMilliseconds(seg.StartUs / 1000L).ToOffset(ICatchParser.TaipeiOffset);
                        string baseName = $"{segTaipei.ToString("yyyy-MM-dd_HHmmss", System.Globalization.CultureInfo.InvariantCulture)}_CAM{key.Cam:D2}_{key.W}x{key.H}";
                        outMp4 = UniqueOutputPath(eventsDir, baseName, codecName, usedEventPaths);
                    }

                    var camAudioSlices = new List<(AudioCodec Codec, string SlicePath, long SliceStartUs)>();
                    try
                    {
                        foreach (var (ak, raw) in audioRawStreams)
                        {
                            if (ak.Cam != key.Cam || raw.ReadStream is null) continue;
                            string ext = ak.Codec == AudioCodec.WavePcm ? "wav" : "aac";
                            string slicePath = Path.Combine(tempDir, $"slice_cam{key.Cam:D2}_{ak.Codec}_{exported + 1}.{ext}");
                            if (SliceAudioSegmentToFile(ak.Codec, raw, seg.StartUs, seg.LastUs, slicePath, out long sliceStartUs) is not null)
                                camAudioSlices.Add((ak.Codec, slicePath, sliceStartUs));
                        }

                        var psi = new ProcessStartInfo(ffmpeg)
                        {
                            UseShellExecute = false,
                            CreateNoWindow = true,
                            RedirectStandardError = true
                        };
                        foreach (var a in new[] { "-nostdin", "-y", "-v", "error", "-f", codecName, "-r", key.Fps.ToString(System.Globalization.CultureInfo.InvariantCulture), "-i", seg.EsPath })
                            psi.ArgumentList.Add(a);
                        foreach (var (aCodec, slicePath, sliceStartUs) in camAudioSlices)
                        {
                            double offsetSec = (sliceStartUs - seg.StartUs) / 1_000_000.0;
                            psi.ArgumentList.Add(offsetSec < 0 ? "-ss" : "-itsoffset");
                            psi.ArgumentList.Add(Math.Abs(offsetSec).ToString("F3", System.Globalization.CultureInfo.InvariantCulture));
                            psi.ArgumentList.Add("-f");
                            psi.ArgumentList.Add(aCodec == AudioCodec.WavePcm ? "wav" : "aac");
                            psi.ArgumentList.Add("-i");
                            psi.ArgumentList.Add(slicePath);
                        }
                        psi.ArgumentList.Add("-map"); psi.ArgumentList.Add("0:v:0");
                        for (int ai = 1; ai <= camAudioSlices.Count; ai++)
                        {
                            psi.ArgumentList.Add("-map"); psi.ArgumentList.Add($"{ai}:a:0");
                        }
                        if (camAudioSlices.Count > 0)
                        {
                            // 不使用 -shortest：音訊若較短（缺口）會讓影片被截斷而遺失畫面。
                            psi.ArgumentList.Add("-c:a"); psi.ArgumentList.Add("aac");
                        }

                        if (fastCopy)
                        {
                            psi.ArgumentList.Add("-c:v"); psi.ArgumentList.Add("copy");
                            if (key.Codec == VideoCodec.Hevc) { psi.ArgumentList.Add("-tag:v"); psi.ArgumentList.Add("hvc1"); }
                        }
                        else
                        {
                            string vEnc = key.Codec == VideoCodec.Hevc ? "libx265" : "libx264";
                            psi.ArgumentList.Add("-vf"); psi.ArgumentList.Add($"setpts=N/({key.Fps}*TB)");
                            psi.ArgumentList.Add("-c:v"); psi.ArgumentList.Add(vEnc);
                            if (key.Codec == VideoCodec.Hevc) { psi.ArgumentList.Add("-tag:v"); psi.ArgumentList.Add("hvc1"); }
                            psi.ArgumentList.Add("-preset"); psi.ArgumentList.Add("veryfast");
                        }
                        psi.ArgumentList.Add("-movflags"); psi.ArgumentList.Add("+faststart");
                        psi.ArgumentList.Add(outMp4);

                        using var p = Process.Start(psi) ?? throw new InvalidOperationException(Strings.Export_FfmpegStartFailed);
                        bool muxOk = false;
                        bool segmentFailed = false;
                        try
                        {
                            string err = await p.StandardError.ReadToEndAsync(ct);
                            await p.WaitForExitAsync(ct);
                            if (p.ExitCode != 0)
                            {
                                // 單一片段無法解碼（例如硬碟環狀覆寫導致該小時開頭資料殘缺）不應讓整個小時匯出失敗：
                                // 略過該片段，仍可輸出其餘正常片段；全部片段都失敗時才回報錯誤。
                                lastFfmpegError = Loc.F(Strings.Export_FfmpegFailed, err);
                                segmentFailed = true;
                            }
                            else muxOk = true;
                        }
                        catch (OperationCanceledException)
                        {
                            try { if (!p.HasExited) p.Kill(entireProcessTree: true); } catch { }
                            throw;
                        }
                        finally
                        {
                            // 失敗或取消時移除不完整的輸出檔，避免留下無法播放的 mp4。
                            if (!muxOk)
                            {
                                try { if (!p.HasExited) p.Kill(entireProcessTree: true); } catch { }
                                try { p.WaitForExit(2000); } catch { }
                                try { if (File.Exists(outMp4)) File.Delete(outMp4); } catch { }
                            }
                        }
                        if (segmentFailed)
                        {
                            var st = DateTimeOffset.FromUnixTimeMilliseconds(seg.StartUs / 1000L).ToOffset(ICatchParser.TaipeiOffset);
                            skipped.Add($"CAM{key.Cam:D2} {key.W}x{key.H} {st:yyyy-MM-dd HH:mm:ss}");
                        }
                        else exported++;
                    }
                    finally
                    {
                        foreach (var (_, slicePath, _) in camAudioSlices)
                        {
                            try { if (File.Exists(slicePath)) File.Delete(slicePath); } catch { }
                        }
                    }
                }
            }

            if (exported == 0 && skipped.Count > 0)
                throw new InvalidOperationException(lastFfmpegError ?? Strings.Export_FailedStatus);

            return (exported, audioRawStreams.Count(kv => kv.Value.Chunks.Count > 0), skipped);
        }
        finally
        {
            // 清理階段不可拋例外（例如磁碟已滿時 Flush 失敗），否則會蓋掉原本的錯誤訊息。
            foreach (var segList in streamSegments.Values)
            {
                foreach (var seg in segList)
                {
                    if (seg.Fs is not null)
                    {
                        try { await seg.Fs.DisposeAsync(); } catch { }
                        seg.Fs = null;
                    }
                }
            }
            foreach (var raw in audioRawStreams.Values)
            {
                if (raw.WriteStream is not null)
                {
                    try { await raw.WriteStream.DisposeAsync(); } catch { }
                    raw.WriteStream = null;
                }
                if (raw.ReadStream is not null)
                {
                    try { await raw.ReadStream.DisposeAsync(); } catch { }
                    raw.ReadStream = null;
                }
            }
            try { Directory.Delete(tempDir, recursive: true); } catch { }
        }
    }

    private async Task ExportSelectedHourAsync()
    {
        if (_isQueueRunning)
        {
            MessageBox.Show(this, Strings.Export_QueueRunning, Strings.Queue_RunningTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (IsBusyIo || _isClosing || IsDisposed) return;
        if (_source is null || _selectedHour is not long hourUnix) return;
        if (!_index.TryGetValue(hourUnix, out var entry)) return;

        (int StartSec, int EndSec, bool FastCopy, bool IncludeAudio, bool IncludeLowFps)? opts;
        try { opts = PromptExportOptions(entry); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, Strings.Common_FormatError, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
        if (opts is null) return;

        string? ffmpeg = EnsureFfmpegPath();
        if (ffmpeg is null) return;

        using var fbd = new FolderBrowserDialog { Description = Strings.Export_ChooseFolder };
        if (!string.IsNullOrWhiteSpace(_settings.LastExportDir) && Directory.Exists(_settings.LastExportDir))
            fbd.InitialDirectory = _settings.LastExportDir;
        if (fbd.ShowDialog(this) != DialogResult.OK) return;

        _settings.LastExportDir = fbd.SelectedPath;
        _settings.Save();

        _btnExport.Enabled = false;
        _btnExportQueue.Enabled = false;
        _btnOpenImg.Enabled = _btnWinDisk.Enabled = _btnSshDisk.Enabled = _btnRecent.Enabled = _btnDisconnect.Enabled = _btnScanGap.Enabled = false;
        bool isFullHour = opts.Value.StartSec == 0 && opts.Value.EndSec >= 3599;
        string rangeLabel = isFullHour
            ? $"{entry.TaipeiTime:yyyy-MM-dd HH:00}"
            : $"{entry.TaipeiTime.AddSeconds(opts.Value.StartSec):yyyy-MM-dd HH:mm:ss}~{entry.TaipeiTime.AddSeconds(opts.Value.EndSec):HH:mm:ss}";
        _lblStatus.Text = Loc.F(Strings.Export_ExportingTo, rangeLabel, fbd.SelectedPath);

        _singleExportCts?.Dispose();
        var exportCts = new CancellationTokenSource();
        _singleExportCts = exportCts;

        try
        {
            (List<VideoPacket>, List<AudioPacket>)? cached =
                _cachedHourUnix == hourUnix && _cachedComplete && _cachedPackets.Count > 0
                    ? (_cachedPackets.ToList(), _cachedAudioPackets.ToList())
                    : null;

            var exportTask = ExportHourRangeCoreAsync(
                _source,
                entry,
                opts.Value.StartSec,
                opts.Value.EndSec,
                fbd.SelectedPath,
                ffmpeg,
                msg => SafeBeginInvoke(() => _lblStatus.Text = Loc.F(Strings.Export_ExportingMsg, rangeLabel, msg)),
                exportCts.Token,
                opts.Value.FastCopy,
                cachedPackets: cached,
                includeAudio: opts.Value.IncludeAudio,
                includeLowFps: opts.Value.IncludeLowFps);
            _singleExportTask = exportTask;
            RefreshControlStates();
            var (exported, audioCount, skippedSegs) = await exportTask;

            _lblStatus.Text = Loc.F(Strings.Export_Done, exported, audioCount, fbd.SelectedPath)
                + FormatSkipped(skippedSegs);
        }
        catch (OperationCanceledException)
        {
            if (!_isClosing && !IsDisposed)
                _lblStatus.Text = Strings.Export_Cancelled;
        }
        catch (Exception ex)
        {
            if (!_isClosing && !IsDisposed)
            {
                MessageBox.Show(this, ex.Message, Strings.Export_FailedTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                _lblStatus.Text = Strings.Export_FailedStatus;
            }
        }
        finally
        {
            _singleExportTask = null;
            if (ReferenceEquals(_singleExportCts, exportCts))
                _singleExportCts = null;
            exportCts.Dispose();
            if (!_isClosing && !IsDisposed)
                RefreshControlStates();
        }
    }

    /// <summary>被略過片段的說明（最多列出 3 個，其餘以「…」表示）。</summary>
    private static string FormatSkipped(IReadOnlyList<string> skipped)
    {
        if (skipped.Count == 0) return "";
        string list = string.Join("; ", skipped.Take(3)) + (skipped.Count > 3 ? " …" : "");
        return Loc.F(Strings.Export_SkippedSuffix, skipped.Count, list);
    }

    private sealed class DiskSpaceLimitException(string message) : IOException(message);

    private static void EnsureDiskSpaceAvailable(string dirPath, int maxUsagePercent)
    {
        if (maxUsagePercent >= 100) return;
        try
        {
            string? root = Path.GetPathRoot(Path.GetFullPath(dirPath));
            if (string.IsNullOrWhiteSpace(root)) return;
            var drive = new DriveInfo(root);
            if (!drive.IsReady || drive.TotalSize <= 0) return;
            double usedPct = 100.0 * (drive.TotalSize - drive.AvailableFreeSpace) / drive.TotalSize;
            if (usedPct >= maxUsagePercent || drive.AvailableFreeSpace < 512L * ICatchParser.MiB)
            {
                throw new DiskSpaceLimitException(
                    Loc.F(Strings.Export_DiskFull, drive.Name, usedPct, maxUsagePercent, drive.AvailableFreeSpace / 1073741824.0));
            }
        }
        catch (DiskSpaceLimitException)
        {
            throw;
        }
        catch
        {
            // Ignore DriveInfo failures on UNC / virtual paths
        }
    }

    internal static (string Summary, bool IsWarning, int RecommendedMaxPct) InspectDestinationDisk(string? dirPath, int configuredMaxPct)
    {
        if (string.IsNullOrWhiteSpace(dirPath))
            return (Strings.Disk_NoOutputFolder, false, 85);

        try
        {
            string full = Path.GetFullPath(dirPath);
            if (full.StartsWith(@"\\", StringComparison.Ordinal))
                return (Strings.Disk_UncPath, false, 85);

            string? root = Path.GetPathRoot(full);
            if (string.IsNullOrWhiteSpace(root))
                return (Strings.Disk_UnknownDestination, false, 85);

            var drive = new DriveInfo(root);
            string kind = drive.DriveType switch
            {
                DriveType.Fixed => Strings.Disk_KindFixed,
                DriveType.Removable => Strings.Disk_KindRemovable,
                DriveType.Network => Strings.Disk_KindNetwork,
                DriveType.Ram => Strings.Disk_KindRam,
                _ => drive.DriveType.ToString()
            };

            if (drive.DriveType == DriveType.Network)
                return (Loc.F(Strings.Disk_NoQuotaCheck, root, kind), false, 85);

            if (!drive.IsReady || drive.TotalSize <= 0)
                return (Loc.F(Strings.Disk_NotReady, root, kind), true, 85);

            string? sysRoot = Path.GetPathRoot(Environment.SystemDirectory);
            bool isSystemDrive = string.Equals(root, sysRoot, StringComparison.OrdinalIgnoreCase);
            string fmt = drive.DriveFormat;
            double totalGiB = drive.TotalSize / 1073741824.0;
            double freeGiB = drive.AvailableFreeSpace / 1073741824.0;
            double usedPct = 100.0 * (drive.TotalSize - drive.AvailableFreeSpace) / drive.TotalSize;

            int recPct = isSystemDrive ? 75 : (drive.TotalSize >= 1000L * 1024 * 1024 * 1024 ? 90 : 80);
            string roleNote = isSystemDrive ? Strings.Disk_RoleSystem : (drive.TotalSize >= 1000L * 1024 * 1024 * 1024 ? Strings.Disk_RoleLargeData : Strings.Disk_RoleGeneral);

            bool warn = false;
            var notes = new List<string>();
            if (fmt.Equals("FAT32", StringComparison.OrdinalIgnoreCase))
            {
                warn = true;
                notes.Add(Strings.Disk_Fat32Warning);
            }
            if (configuredMaxPct < 100 && usedPct >= configuredMaxPct)
            {
                warn = true;
                notes.Add(Loc.F(Strings.Disk_LimitReached, configuredMaxPct));
            }
            string extra = notes.Count > 0 ? Strings.Disk_NoteSeparator + string.Join(Strings.Disk_NoteJoin, notes) : "";
            return (Loc.F(Strings.Disk_Summary, root, kind, isSystemDrive ? Strings.Disk_SystemSuffix : "", fmt, freeGiB, totalGiB, usedPct, roleNote, extra), warn, recPct);
        }
        catch
        {
            return (Strings.Disk_DetectFailed, false, 85);
        }
    }

    private string? ResolveFfmpegPath() => FfmpegLocator.Resolve(_settings.FfmpegPath).Path;

    private string? EnsureFfmpegPath()
    {
        string? resolved = ResolveFfmpegPath();
        if (resolved is not null) return resolved;

        var btnWinget = new TaskDialogCommandLinkButton(Strings.Ffmpeg_WingetTitle, Strings.Ffmpeg_WingetDesc);
        var btnWeb = new TaskDialogCommandLinkButton(Strings.Ffmpeg_WebTitle, Strings.Ffmpeg_WebDesc);
        var btnBrowse = new TaskDialogCommandLinkButton(Strings.Ffmpeg_BrowseTitle, Strings.Ffmpeg_BrowseDesc);

        var page = new TaskDialogPage
        {
            Caption = Strings.Ffmpeg_MissingCaption,
            Heading = Strings.Ffmpeg_MissingHeading,
            Text = Strings.Ffmpeg_MissingText,
            Icon = TaskDialogIcon.Warning,
            Buttons = { btnWinget, btnWeb, btnBrowse, TaskDialogButton.Cancel }
        };

        var result = TaskDialog.ShowDialog(this, page);
        if (result == btnWinget)
        {
            Process.Start(new ProcessStartInfo("powershell", "-NoExit -Command \"winget install Gyan.FFmpeg\"") { UseShellExecute = true });
            _lblStatus.Text = Strings.Ffmpeg_WingetOpened;
            return null;
        }
        if (result == btnWeb)
        {
            Process.Start(new ProcessStartInfo("https://ffmpeg.org/download.html") { UseShellExecute = true });
            return null;
        }
        if (result == btnBrowse)
        {
            using var ofd = new OpenFileDialog { Filter = "FFmpeg|ffmpeg.exe|Executable|*.exe", Title = Strings.Ffmpeg_ChooseExe };
            if (ofd.ShowDialog(this) == DialogResult.OK && File.Exists(ofd.FileName))
            {
                _settings.FfmpegPath = ofd.FileName;
                _settings.Save();
                return ofd.FileName;
            }
        }
        return null;
    }
}
