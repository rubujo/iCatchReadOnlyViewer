using System.ComponentModel;

namespace iCatchReadOnlyViewer;

// 防止 Visual Studio 將此 partial 檔當成表單開啟設計工具（設計工具只會處理檔案中的第一個型別）。
[DesignerCategory("")]
internal static class MainFormSourceDesignerGuard;

// 資料來源載入、索引、掃描與行事曆
public sealed partial class MainForm
{
    private async Task OpenLocalFileAsync(string path)
    {
        if (IsBusyIo || _isClosing || IsDisposed) return;
        string ext = Path.GetExtension(path);
        if (ext.Equals(".json", StringComparison.OrdinalIgnoreCase))
        {
            LoadVirtualIndexFile(path);
            _settings.AddRecent(new RecentSourceEntry("json", Loc.F(Strings.Src_IndexLabel, Path.GetFileName(path)), path));
            return;
        }
        if (ext.Equals(".tsv", StringComparison.OrdinalIgnoreCase))
        {
            LoadCandidatesTsvFile(path);
            _settings.AddRecent(new RecentSourceEntry("tsv", Loc.F(Strings.Src_CandidatesLabel, Path.GetFileName(path)), path));
            return;
        }
        ImageDiskSource src;
        try { src = new ImageDiskSource(path); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            MessageBox.Show(this, ex.Message, Strings.Open_FailedTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        _settings.AddRecent(new RecentSourceEntry("img", src.DisplayName, path));
        await LoadIndexAsync(src);
    }

    private void LoadVirtualIndexFile(string path)
    {
        try
        {
            var dict = JsonSerializer.Deserialize<Dictionary<string, long>>(File.ReadAllText(path));
            if (dict is null || dict.Count == 0)
            {
                MessageBox.Show(this, Strings.Src_JsonNoRecords, Strings.Src_VirtualIndexTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            int added = 0;
            foreach (var (k, offset) in dict)
            {
                if (!long.TryParse(k, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out long hourUnix) || !IsValidIndexHour(hourUnix) || offset < 0 || _index.ContainsKey(hourUnix)) continue;
                var dt = DateTimeOffset.FromUnixTimeSeconds(hourUnix).ToOffset(ICatchParser.TaipeiOffset);
                _index[hourUnix] = new HourEntry(hourUnix, dt, offset, 0, -1);
                added++;
            }
            _hasVirtualIndex = true;
            RebuildDayMapAndRefresh(Loc.F(Strings.Src_VirtualLoaded, added, Path.GetFileName(path), _index.Count) +
                                    (_source is null ? Strings.Src_OpenToPlaySuffix : Strings.Src_Period));
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, Loc.F(Strings.Src_VirtualReadFailed, ex.Message), Strings.Common_Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// 匯入全碟掃描產生的 candidates.tsv，依小時合併相鄰區段範圍並補入目前缺少的索引小時。
    /// </summary>
    private void LoadCandidatesTsvFile(string path)
    {
        try
        {
            using var sr = new StreamReader(path);
            string? headerLine = sr.ReadLine();
            if (string.IsNullOrWhiteSpace(headerLine))
            {
                MessageBox.Show(this, Strings.Src_TsvEmpty, Strings.Src_CandidatesTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var headers = headerLine.Split('\t');
            var colMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < headers.Length; i++)
                colMap[headers[i].Trim()] = i;

            int FindCol(params string[] names)
            {
                foreach (var n in names)
                    if (colMap.TryGetValue(n, out int idx)) return idx;
                return -1;
            }

            int colStart = FindCol("range_start", "start_offset", "offset");
            int colEnd = FindCol("range_end", "end_offset");
            int colFirstUs = FindCol("first_timestamp_us", "start_us");
            int colHour = FindCol("hour", "hour_label", "taipei_hour");
            if (colStart < 0 || colEnd < 0 || (colFirstUs < 0 && colHour < 0))
            {
                MessageBox.Show(this,
                    Strings.Src_TsvBadColumns,
                    Strings.Src_CandidatesTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var grouped = new Dictionary<long, (long MinStart, long MaxEnd)>();
            string? line;
            while ((line = sr.ReadLine()) is not null)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var cols = line.Split('\t');
                if (cols.Length <= colStart || cols.Length <= colEnd) continue;
                if (!long.TryParse(cols[colStart].Trim(), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out long rStart) ||
                    !long.TryParse(cols[colEnd].Trim(), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out long rEnd))
                    continue;
                if (rStart < 0 || rEnd <= rStart) continue;

                long hourUnix = 0;
                bool hasHour = false;
                if (colFirstUs >= 0 && cols.Length > colFirstUs && long.TryParse(cols[colFirstUs].Trim(), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out long firstUs) && firstUs > 0)
                {
                    long sec = firstUs / 1_000_000L;
                    hourUnix = sec - ((sec % 3600L + 3600L) % 3600L);
                    hasHour = true;
                }
                else if (colHour >= 0 && cols.Length > colHour)
                {
                    string hStr = cols[colHour].Trim().Replace('_', ' ');
                    if (DateTime.TryParse(hStr, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var dtParsed))
                    {
                        var dto = new DateTimeOffset(DateTime.SpecifyKind(dtParsed, DateTimeKind.Unspecified), ICatchParser.TaipeiOffset);
                        long sec = dto.ToUnixTimeSeconds();
                        hourUnix = sec - ((sec % 3600L + 3600L) % 3600L);
                        hasHour = true;
                    }
                }
                if (!hasHour || !IsPlausibleHourUnix(hourUnix)) continue;

                if (grouped.TryGetValue(hourUnix, out var cur))
                    grouped[hourUnix] = (Math.Min(cur.MinStart, rStart), Math.Max(cur.MaxEnd, rEnd));
                else
                    grouped[hourUnix] = (rStart, rEnd);
            }

            int added = 0, skipped = 0;
            foreach (var (hourUnix, span) in grouped)
            {
                if (_index.ContainsKey(hourUnix))
                {
                    skipped++;
                    continue;
                }
                var dt = DateTimeOffset.FromUnixTimeSeconds(hourUnix).ToOffset(ICatchParser.TaipeiOffset);
                _index[hourUnix] = new HourEntry(hourUnix, dt, span.MinStart, 0, -1, span.MaxEnd);
                added++;
            }

            _hasVirtualIndex = true;
            RebuildDayMapAndRefresh(Loc.F(Strings.Src_TsvImported, Path.GetFileName(path), added, skipped, _index.Count) +
                                    (_source is null ? Strings.Src_OpenToPlayExportSuffix : Strings.Src_Period));
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, Loc.F(Strings.Src_TsvReadFailed, ex.Message), Strings.Common_Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>外部匯入檔案的時間戳必須落在合理範圍（2017–2036），否則 FromUnixTimeSeconds 會丟例外或產生垃圾資料。</summary>
    private static bool IsPlausibleHourUnix(long hourUnix) => hourUnix is >= 1_500_000_000L and <= 2_100_000_000L;

    internal static bool IsValidIndexHour(long hourUnix) => IsPlausibleHourUnix(hourUnix) && hourUnix % 3600L == 0;

    private void RebuildDayMapAndRefresh(string statusMessage)
    {
        _byDay = [with(capacity: 600)];
        foreach (var entry in _index.Values)
        {
            var day = entry.TaipeiTime.Date;
            if (!_byDay.TryGetValue(day, out var list))
            {
                list = [with(capacity: 24)];
                _byDay[day] = list;
            }
            list.Add(entry);
        }
        if (_byDay.Count > 0)
        {
            var latestDay = _byDay.Keys.Max();
            SelectDay(latestDay);
            SetDtpJumpValue(_byDay[latestDay][0].TaipeiTime.DateTime);
        }
        else
        {
            _selectedDay = null;
            RenderCalendar();
            _hoursPanel.Controls.Clear();
        }
        _lblStatus.Text = statusMessage;
        RefreshControlStates();
    }

    private void ShowRecentMenu()
    {
        _recentMenu.Items.Clear();
        if (_settings.RecentSources.Count == 0)
        {
            _recentMenu.Items.Add(new ToolStripMenuItem(Strings.Src_NoRecent) { Enabled = false });
        }
        else
        {
            foreach (var r in _settings.RecentSources)
            {
                var item = new ToolStripMenuItem(r.Label);
                item.Click += async (_, _) =>
                {
                    switch (r.Kind)
                    {
                        case "img" or "json" or "tsv":
                            if (!File.Exists(r.TargetOrPath))
                            {
                                MessageBox.Show(this, Loc.F(Strings.Src_FileNotFound, r.TargetOrPath), Strings.Src_RecentTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                return;
                            }
                            await OpenLocalFileAsync(r.TargetOrPath);
                            break;
                        case "mp4dir":
                            if (!Directory.Exists(r.TargetOrPath))
                            {
                                MessageBox.Show(this, Loc.F(Strings.Src_FolderNotFound, r.TargetOrPath), Strings.Src_RecentTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                return;
                            }
                            await LoadMp4FolderAsync(r.TargetOrPath);
                            break;
                        case "win":
                            WindowsPhysicalDiskSource winSrc;
                            try { winSrc = new WindowsPhysicalDiskSource(r.Device, r.Model, r.SizeBytes); }
                            catch (ArgumentException ex)
                            {
                                MessageBox.Show(this, ex.Message, Strings.Src_RecentTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                return;
                            }
                            await LoadIndexAsync(winSrc);
                            break;
                        case "ssh":
                            var sshSrc = new SshDiskSource(this, r.TargetOrPath, r.Device, r.Model, r.AuthMode, r.PrivateKeyPath, settings: _settings);
                            await LoadIndexAsync(sshSrc);
                            break;
                    }
                };
                _recentMenu.Items.Add(item);
            }
            _recentMenu.Items.Add(new ToolStripSeparator());
            var clearRecentItem = new ToolStripMenuItem(Strings.Src_ClearRecent);
            clearRecentItem.Click += (_, _) =>
            {
                _settings.ClearRecent();
                _lblStatus.Text = Strings.Src_RecentCleared;
            };
            _recentMenu.Items.Add(clearRecentItem);
        }
        if (_settings.SavedSshSecrets.Count > 0 || _settings.SshProfiles.Any(p => !string.IsNullOrEmpty(p.ProtectedPasswordBase64)))
        {
            var clearSecretsItem = new ToolStripMenuItem(Strings.Src_ClearSecrets);
            clearSecretsItem.Click += (_, _) =>
            {
                if (MessageBox.Show(this, Strings.Src_ClearSecretsConfirm, Strings.Src_ClearSecretsTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;
                _settings.ClearAllSavedSecrets();
                _lblStatus.Text = Strings.Src_SecretsCleared;
            };
            _recentMenu.Items.Add(clearSecretsItem);
        }
        _recentMenu.Show(_btnRecent, new Point(0, _btnRecent.Height));
    }

    private async Task DisconnectSourceAsync()
    {
        if (_isQueueRunning)
        {
            var confirm = MessageBox.Show(
                this,
                Strings.Src_DisconnectStopsQueue,
                Strings.Queue_RunningTitle,
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes) return;
            await CancelAndWaitQueueAsync();
        }
        if (_singleExportTask is { IsCompleted: false })
        {
            _singleExportCts?.Cancel();
            try { await _singleExportTask; } catch { }
        }
        if (_scanTask is { IsCompleted: false })
        {
            _scanCts?.Cancel();
            try { await _scanTask; } catch { }
        }
        ClearExportQueue();
        await StopAudioReplayAsync();
        await StopStreamAsync();
        ResetDynamicCameras();
        _cachedHourUnix = null;
        _cachedPackets = [];
        _cachedAudioPackets = [];
        _cachedComplete = false;
        _selectedHour = null;
        _eventsList.Items.Clear();
        ResetPlaybackClockAndSeekBar();
        _source?.Dispose();
        _source = null;
        _mp4RootDir = null;
        _mp4HourFiles.Clear();
        _mp4ActiveFiles.Clear();
        _index.Clear();
        _byDay.Clear();
        _selectedDay = null;
        _hasVirtualIndex = false;
        _hasLoadedSource = false;
        _lblSource.Text = Strings.Src_NoSource;
        ApplySourceLabelTheme(ThemeManager.GetPalette(_settings.ThemeMode));
        RenderCalendar();
        _hoursPanel.Controls.Clear();
        RefreshControlStates();
        _lblStatus.Text = Strings.Src_Disconnected;
    }

    private async Task LoadIndexAsync(IDiskSource source)
    {
        if (_isClosing || IsDisposed)
        {
            source.Dispose();
            return;
        }
        if (_isQueueRunning)
        {
            var confirm = MessageBox.Show(
                this,
                Strings.Src_SwitchStopsQueue,
                Strings.Queue_RunningTitle,
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes)
            {
                source.Dispose();
                return;
            }
            await CancelAndWaitQueueAsync();
            if (_isClosing || IsDisposed) { source.Dispose(); return; }
        }
        ClearExportQueue();

        await StopAudioReplayAsync();
        await StopStreamAsync();
        if (_isClosing || IsDisposed) { source.Dispose(); return; }
        ResetDynamicCameras();
        _cachedHourUnix = null;
        _cachedPackets = [];
        _cachedAudioPackets = [];
        _cachedComplete = false;
        _selectedHour = null;
        _eventsList.Items.Clear();
        ResetPlaybackClockAndSeekBar();
        _source?.Dispose();
        _source = source;
        _mp4RootDir = null;
        _mp4HourFiles.Clear();
        _mp4ActiveFiles.Clear();
        _lblSource.Text = source.DisplayName;
        _hasLoadedSource = true;
        ApplySourceLabelTheme(ThemeManager.GetPalette(_settings.ThemeMode));
        _lblStatus.Text = Loc.F(Strings.Src_ReadingIndex, source.DisplayName);
        _btnOpenImg.Enabled = _btnWinDisk.Enabled = _btnSshDisk.Enabled = _btnRecent.Enabled = false;

        _loadIndexCts?.Cancel();
        _loadIndexCts?.Dispose();
        _loadIndexCts = new CancellationTokenSource();
        var loadCt = _loadIndexCts.Token;

        try
        {
            var prevVirtual = _hasVirtualIndex ? new Dictionary<long, HourEntry>(_index) : null;
            var readTask = source.ReadIndexAsync(loadCt);
            _loadIndexTask = readTask;
            RefreshControlStates();
            byte[] rawIndex = await readTask;
            loadCt.ThrowIfCancellationRequested();
            if (_isClosing || IsDisposed) return;
            var report = await Task.Run(() => ICatchParser.ParseIndexDetailed(rawIndex), loadCt);
            if (_isClosing || IsDisposed) return;
            _index = report.Hours;
            int mergedVirtual = 0;
            if (prevVirtual is not null)
            {
                foreach (var (k, v) in prevVirtual)
                {
                    if (_index.TryAdd(k, v)) mergedVirtual++;
                }
            }
            _hasVirtualIndex = false;

            _byDay = [with(capacity: 600)];
            foreach (var entry in _index.Values)
            {
                var day = entry.TaipeiTime.Date;
                if (!_byDay.TryGetValue(day, out var list))
                {
                    list = [with(capacity: 24)];
                    _byDay[day] = list;
                }
                list.Add(entry);
            }

            new
            {
                來源 = source.DisplayName,
                總掃描Tag數 = report.TotalMatches,
                有效小時數 = _index.Count,
                有效天數 = _byDay.Count,
                最早時段 = _index.Values.FirstOrDefault()?.TaipeiTime.ToString("yyyy-MM-dd HH:00"),
                最晚時段 = _index.Values.LastOrDefault()?.TaipeiTime.ToString("yyyy-MM-dd HH:00"),
                異常或衝突筆數 = report.Anomalies.Count
            }.Dump("1. 索引總覽");

            _byDay.OrderBy(kv => kv.Key)
                .GroupBy(kv => kv.Key.ToString("yyyy-MM"))
                .Select(g => new
                {
                    月份 = g.Key,
                    天數 = g.Count(),
                    小時數 = g.Sum(x => x.Value.Count),
                    首日 = g.Min(x => x.Key).ToString("yyyy-MM-dd"),
                    末日 = g.Max(x => x.Key).ToString("yyyy-MM-dd"),
                })
                .Dump("2. 依月份統計");

            _byDay.OrderByDescending(kv => kv.Key)
                .Select(kv => new
                {
                    日期 = kv.Key.ToString("yyyy-MM-dd"),
                    小時數 = kv.Value.Count,
                    時段 = string.Join(", ", kv.Value.Select(h => h.TaipeiTime.ToString("HH"))),
                    最小Offset_GiB = Math.Round(kv.Value.Min(h => h.Offset) / 1073741824.0, 2),
                    最大Offset_GiB = Math.Round(kv.Value.Max(h => h.Offset) / 1073741824.0, 2),
                })
                .Dump("3. 每日明細（由新到舊）");

            if (report.Anomalies.Count > 0)
                report.Anomalies.Dump("4. 異常或衝突 HOUR_ 紀錄");

            if (_byDay.Count > 0)
            {
                var latestDay = _byDay.Keys.Max();
                SelectDay(latestDay);
                SetDtpJumpValue(_byDay[latestDay][0].TaipeiTime.DateTime);
                _btnJump.Enabled = true;
                _lblStatus.Text = Loc.F(Strings.Src_LoadedHours, _index.Count, _byDay.Count) +
                                  (mergedVirtual > 0 ? Loc.F(Strings.Src_KeptVirtual, mergedVirtual) : "") +
                                  Strings.Src_PickHint;
            }
            else
            {
                _selectedDay = null;
                RenderCalendar();
                _hoursPanel.Controls.Clear();
                _lblStatus.Text = Strings.Src_NoValidIndex;
            }
        }
        catch (OperationCanceledException)
        {
            if (_isClosing || IsDisposed) return;
            RollbackFailedLoad(Strings.Src_LoadCancelled);
        }
        catch (Exception ex)
        {
            if (_isClosing || IsDisposed) return;
            RollbackFailedLoad(Strings.Src_IndexReadFailed);
            MessageBox.Show(this, ex.Message, Strings.Src_ReadFailedTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _loadIndexTask = null;
            _loadIndexCts?.Dispose();
            _loadIndexCts = null;
            if (!_isClosing && !IsDisposed)
                RefreshControlStates();
        }
    }

    private void RollbackFailedLoad(string statusText)
    {
        _source?.Dispose();
        _source = null;
        _hasLoadedSource = false;
        _lblSource.Text = Strings.Src_NoSource;
        ApplySourceLabelTheme(ThemeManager.GetPalette(_settings.ThemeMode));
        _index.Clear();
        _byDay.Clear();
        _selectedDay = null;
        _hasVirtualIndex = false;
        RenderCalendar();
        _hoursPanel.Controls.Clear();
        _lblStatus.Text = statusText;
    }

    private async Task ScanUnindexedGapAsync()
    {
        if (_source is null || IsBusyIo || _isClosing || IsDisposed) return;
        await StopAudioReplayAsync();
        await StopStreamAsync();

        // Auto-detect largest unindexed gap > 1 GiB (e.g., 3124.25 GiB -> 3725.93 GiB)
        var ordered = _index.Values.OrderBy(e => e.Offset).ToList();
        long gapStart = ICatchParser.DataBase, gapStop = 0, bestLen = 0;
        for (int i = 0; i < ordered.Count - 1; i++)
        {
            long len = ordered[i + 1].Offset - ordered[i].Offset;
            if (len > bestLen) { bestLen = len; gapStart = ordered[i].Offset; gapStop = ordered[i + 1].Offset; }
        }
        if (ordered.Count > 0 && bestLen <= 1024L * ICatchParser.MiB)
        {
            gapStart = ordered[^1].Offset;
            gapStop = 0;
        }

        string stopLabel = gapStop > 0 ? $"{gapStop / 1073741824.0:F2} GiB" : Strings.Src_DiskEnd;
        string lenLabel = gapStop > 0 ? Loc.F(Strings.Src_ApproxGiB, (gapStop - gapStart) / 1073741824.0) : "";
        var choice = MessageBox.Show(this,
            Loc.F(Strings.Src_ScanModePrompt, gapStart / 1073741824.0, stopLabel, lenLabel),
            Strings.Src_ScanTitle, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        if (choice == DialogResult.Cancel)
            return;
        bool fullScan = choice == DialogResult.Yes;
        if (fullScan)
        {
            gapStart = 0;
            gapStop = 0;
        }

        _scanCts?.Dispose();
        _scanCts = new CancellationTokenSource();
        try
        {
            var scanTask = _source.ScanGapAsync(gapStart, gapStop, (pct, cnt) =>
            {
                string modeLabel = fullScan ? Strings.Src_ModeFull : Strings.Src_ModeQuick;
                SafeBeginInvoke(() => _lblStatus.Text = Loc.F(Strings.Src_Scanning, modeLabel, pct, cnt));
            }, _scanCts.Token, fullScan);
            _scanTask = scanTask;
            RefreshControlStates();
            var found = await scanTask;

            int added = 0;
            foreach (var entry in found)
            {
                if (_index.TryAdd(entry.HourUnix, entry))
                {
                    added++;
                    var day = entry.TaipeiTime.Date;
                    if (!_byDay.TryGetValue(day, out var list))
                    {
                        list = [with(capacity: 24)];
                        _byDay[day] = list;
                    }
                    list.Add(entry);
                }
            }
            foreach (var list in _byDay.Values) list.Sort((a, b) => a.HourUnix.CompareTo(b.HourUnix));

            _btnSaveIndex.Enabled = _index.Count > 0;
            _btnExportQueue.Enabled = _source is not null && _index.Count > 0;
            if (found.Count > 0)
            {
                var firstNewDay = found[0].TaipeiTime.Date;
                SelectDay(firstNewDay);
                found.Select(h => new { 時段 = h.TaipeiTime.ToString("yyyy-MM-dd HH:00"), Offset_GiB = Math.Round(h.Offset / 1073741824.0, 2) })
                    .Dump("5. 掃描補回的無索引時段");
            }
            else
            {
                RenderCalendar();
            }
            _lblStatus.Text = Loc.F(Strings.Src_ScanDone, added, _index.Count, _byDay.Count);
        }
        catch (OperationCanceledException)
        {
            if (_isClosing || IsDisposed) return;
            _lblStatus.Text = Strings.Src_ScanCancelled;
        }
        catch (Exception ex)
        {
            if (_isClosing || IsDisposed) return;
            MessageBox.Show(this, ex.Message, Strings.Src_ScanFailedTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
            _lblStatus.Text = Strings.Src_ScanFailed;
        }
        finally
        {
            _scanTask = null;
            _scanCts?.Dispose();
            _scanCts = null;
            if (!_isClosing && !IsDisposed)
                RefreshControlStates();
        }
    }

    private void SaveVirtualIndex()
    {
        if (_index.Count == 0) return;
        using var sfd = new SaveFileDialog
        {
            Filter = "JSON Files|*.json",
            FileName = "icatch-virtual-index.json",
            Title = Strings.Src_SaveIndexTitle
        };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;
        var dict = _index.ToDictionary(kv => kv.Key.ToString(System.Globalization.CultureInfo.InvariantCulture), kv => kv.Value.Offset);
        try
        {
            File.WriteAllText(sfd.FileName, JsonSerializer.Serialize(dict));
            _lblStatus.Text = Loc.F(Strings.Src_IndexSaved, _index.Count, sfd.FileName);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, Loc.F(Strings.Src_IndexWriteFailed, ex.Message), Strings.Export_FailedTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void SetDtpJumpValue(DateTime val)
    {
        if (val < _dtpJump.MinDate) val = _dtpJump.MinDate;
        else if (val > _dtpJump.MaxDate) val = _dtpJump.MaxDate;
        _suppressDtpSync = true;
        try { _dtpJump.Value = val; }
        finally { _suppressDtpSync = false; }
    }

    private void PopulateHourEventsList(long hourUnix, List<HourEventSegment> items)
    {
        if (_isClosing || IsDisposed || _selectedHour != hourUnix) return;
        _eventsList.BeginUpdate();
        try
        {
            _eventsList.Items.Clear();
            foreach (var item in items)
                _eventsList.Items.Add(item);
        }
        finally { _eventsList.EndUpdate(); ListFit.FitHorizontal(_eventsList); }
        RefreshControlStates();
    }

    private async Task JumpToSelectedEventAsync()
    {
        if (_eventsList.SelectedItem is not HourEventSegment ev) return;
        if (_selectedHour is not long hourUnix || !_index.TryGetValue(hourUnix, out var entry)) return;
        if (IsMp4FolderMode)
        {
            if (_mp4HourFiles.TryGetValue(hourUnix, out var list))
            {
                var mp4 = list.FirstOrDefault(f => f.IsEvent && f.Camera == ev.Camera && f.OffsetSec == ev.StartSec && f.Width == ev.Width && f.Height == ev.Height);
                if (mp4 is not null)
                    await StartMp4HourPreviewAsync(entry, ev.StartSec, (ev.Camera, mp4));
            }
            return;
        }
        var profile = new StreamProfile(ev.Codec, ev.Width, ev.Height, ev.Fps);
        await StartHourPreviewAsync(entry, Math.Clamp(ev.StartSec, 0, 3599), (ev.Camera, profile, ev.EndUs));
    }

    private void SelectDay(DateTime day)
    {
        _selectedDay = day.Date;
        _calMonth = new DateTime(day.Year, day.Month, 1);
        SetDtpJumpValue(day.Date + _dtpJump.Value.TimeOfDay);
        RenderCalendar();
        ShowHoursForDay(day.Date);
    }

    private static void AttachExactColorPaint(Button btn)
    {
        btn.Paint += (s, e) =>
        {
            if (s is not Button b) return;
            using var bg = new SolidBrush(b.BackColor);
            e.Graphics.FillRectangle(bg, b.ClientRectangle);
            using var pen = new Pen(b.FlatAppearance.BorderColor);
            e.Graphics.DrawRectangle(pen, 0, 0, b.Width - 1, b.Height - 1);
            TextRenderer.DrawText(
                e.Graphics,
                b.Text,
                b.Font,
                b.ClientRectangle,
                b.ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        };
    }

    private void RenderCalendar()
    {
        var p = ThemeManager.GetPalette(_settings.ThemeMode);
        _lblMonth.Text = Loc.F(Strings.Cal_MonthFormat, _calMonth);
        int firstDow = (int)_calMonth.DayOfWeek;
        int daysInMonth = DateTime.DaysInMonth(_calMonth.Year, _calMonth.Month);
        for (int i = 0; i < 42; i++)
        {
            var btn = _calDays[i];
            int dayNum = i - firstDow + 1;
            if (dayNum < 1 || dayNum > daysInMonth)
            {
                btn.Visible = false;
                btn.Tag = null;
                continue;
            }
            btn.Visible = true;
            var d = new DateTime(_calMonth.Year, _calMonth.Month, dayNum);
            btn.Text = dayNum.ToString();
            btn.Tag = d;
            bool hasData = _byDay.TryGetValue(d, out var dayList) && dayList.Count > 0;
            btn.TabStop = hasData;
            btn.Cursor = hasData ? Cursors.Hand : Cursors.Default;
            if (!hasData)
            {
                btn.BackColor = p.CalEmptyBack;
                btn.ForeColor = p.CalEmptyFore;
                btn.FlatAppearance.BorderColor = p.CalEmptyBorder;
                btn.FlatAppearance.MouseOverBackColor = p.CalEmptyBack;
                btn.FlatAppearance.MouseDownBackColor = p.CalEmptyBack;
            }
            else
            {
                btn.FlatAppearance.MouseOverBackColor = Color.Empty;
                btn.FlatAppearance.MouseDownBackColor = Color.Empty;
                if (_selectedDay == d)
                {
                    btn.BackColor = p.CalSelectedBack;
                    btn.ForeColor = p.CalSelectedFore;
                    btn.FlatAppearance.BorderColor = p.CalSelectedBorder;
                }
                else if (dayList!.All(h => h.DiskPos < 0))
                {
                    // Recovered from unindexed gap scan
                    btn.BackColor = p.CalRecoveredBack;
                    btn.ForeColor = p.CalRecoveredFore;
                    btn.FlatAppearance.BorderColor = p.CalRecoveredBorder;
                }
                else
                {
                    btn.BackColor = p.CalNormalBack;
                    btn.ForeColor = p.CalNormalFore;
                    btn.FlatAppearance.BorderColor = p.CalNormalBorder;
                }
            }
        }
        RefreshControlStates();
    }

    private void ShowHoursForDay(DateTime day)
    {
        _hoursPanel.Controls.Clear();
        if (!_byDay.TryGetValue(day, out var entries)) return;

        foreach (var entry in entries)
        {
            var btn = new Button
            {
                Text = entry.TaipeiTime.ToString("HH:00"),
                Width = 76,
                Height = 40,
                Margin = new Padding(3),
                FlatStyle = FlatStyle.Flat,
                Tag = entry
            };
            AttachExactColorPaint(btn);
            btn.Click += async (_, _) => await StartHourPreviewAsync(entry);
            _hoursPanel.Controls.Add(btn);
        }
        HighlightHourButtons();
        RefreshControlStates();
    }

    private void HighlightHourButtons()
    {
        var p = ThemeManager.GetPalette(_settings.ThemeMode);
        foreach (Button btn in _hoursPanel.Controls.OfType<Button>())
        {
            bool active = btn.Tag is HourEntry e && _selectedHour == e.HourUnix;
            btn.BackColor = active ? p.HourActiveBack : p.HourNormalBack;
            btn.ForeColor = active ? p.HourActiveFore : p.HourNormalFore;
            btn.FlatAppearance.BorderColor = active ? p.HourActiveBorder : p.HourNormalBorder;
        }
    }
}
