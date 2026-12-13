using System.ComponentModel;

namespace iCatchReadOnlyViewer;

// 防止 Visual Studio 將此 partial 檔當成表單開啟設計工具（設計工具只會處理檔案中的第一個型別）。
[DesignerCategory("")]
internal static class MainFormLayoutDesignerGuard;

// 版面、主題、縮放與攝影機圖磚
public sealed partial class MainForm
{
    private bool _languageChangePending;

    /// <summary>iCATCH 封包的攝影機編號為 0–31（顯示為 1–32）；檔名來源的編號也以此為上限，避免異常檔名建立大量圖磚。</summary>
    internal const int MaxCameraNumber = 32;

    /// <summary>UI 語言改變：寫入設定並詢問是否立即重新啟動（WinForms 的 resx 本地化在表單建立時套用）。</summary>
    private void OnLanguageChanged()
    {
        string selected = _cmbLanguage.SelectedIndex switch
        {
            1 => Loc.TraditionalChinese,
            2 => Loc.English,
            _ => Loc.AutoLanguage
        };
        if (selected == Loc.Normalize(_settings.Language) || _languageChangePending) return;

        _settings.Language = selected;
        _settings.Save();

        _languageChangePending = true;
        try
        {
            if (MessageBox.Show(this, Strings.Lang_RestartPrompt, Strings.Lang_RestartTitle,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                Application.Restart();
                Close();
            }
        }
        finally { _languageChangePending = false; }
    }

    private void ApplyTheme()
    {
        var p = ThemeManager.ApplyTheme(this, _settings.ThemeMode);
        _topBar.BackColor = p.Surface;
        _playbackBar.BackColor = p.Surface;
        _leftPanel.BackColor = p.Surface;
        _calendarBox.BackColor = p.Surface;
        _calGrid.BackColor = p.Surface;
        _hoursPanel.BackColor = p.Surface;
        _eventsList.BackColor = p.Surface;
        _eventsList.ForeColor = p.TextPrimary;
        _lblEventsTitle.ForeColor = p.TextPrimary;
        _lblStatus.BackColor = p.SurfaceAlt;
        _lblStatus.ForeColor = p.TextPrimary;
        _lblClock.ForeColor = p.TextPrimary;
        _recentMenu.BackColor = p.Surface;
        _recentMenu.ForeColor = p.TextPrimary;

        foreach (var wLbl in _weekdayLabels)
        {
            if (wLbl is null) continue;
            wLbl.BackColor = p.Surface;
            wLbl.ForeColor = p.CalWeekday;
        }

        ApplySourceLabelTheme(p);
        foreach (var tile in _tiles.Values)
            ApplyTileTheme(tile, p);

        RenderCalendar();
        HighlightHourButtons();
        if (_queueDialog is not null && !_queueDialog.IsDisposed)
            ThemeManager.ApplyTheme(_queueDialog, _settings.ThemeMode);
    }

    private void ApplySourceLabelTheme(ThemePalette p)
    {
        _lblSource.BackColor = _hasLoadedSource ? p.SourceLoadedBack : p.SourceIdleBack;
        _lblSource.ForeColor = _hasLoadedSource ? p.SourceLoadedFore : p.SourceIdleFore;
    }

    private static void ApplyTileTheme(CameraTile tile, ThemePalette p)
    {
        tile.Container.BackColor = p.Surface;
        tile.Header.BackColor = p.TileHeaderBack;
        if (tile.ZoomButton.Parent is { } rightPanel && rightPanel != tile.Header)
            rightPanel.BackColor = p.TileHeaderBack;
        tile.Title.BackColor = Color.Transparent;
        tile.Title.ForeColor = tile.EventProfileUntilUs > 0 ? p.WarningFore : p.TileHeaderFore;
        tile.ZoomButton.BackColor = p.TileButtonBack;
        tile.ZoomButton.ForeColor = p.TileHeaderFore;
        tile.ZoomButton.FlatAppearance.BorderColor = p.TileButtonBorder;
        tile.ProfileSelector.BackColor = p.InputBack;
        tile.ProfileSelector.ForeColor = p.TextPrimary;
        tile.EmptyLabel.BackColor = p.IsDark ? Color.FromArgb(14, 18, 26) : Color.FromArgb(228, 234, 242);
        tile.EmptyLabel.ForeColor = p.TextMuted;
        tile.View.BackColor = Color.Black;
    }

    private CameraTile CreateTile(int cam)
    {
        var control = new CameraTileControl(cam);
        var profileSel = control.ProfileSelector;
        control.ZoomButton.Click += (_, _) => SetZoom(_zoomedCam == cam ? null : cam);

        var player = new MediaPlayer(_libVlc) { EnableMouseInput = false, EnableKeyInput = false };
        control.View.MediaPlayer = player;

        var tile = new CameraTile { Camera = cam, Container = control, Header = control.Header, Title = control.TitleLabel, ProfileSelector = profileSel, ZoomButton = control.ZoomButton, EmptyLabel = control.EmptyLabel, View = control.View, Player = player };
        profileSel.SelectedIndexChanged += async (_, _) =>
        {
            if (_isClosing || IsDisposed || tile.SuppressProfileEvent) return;
            if (IsMp4FolderMode && profileSel.SelectedItem is Mp4FileEntry mp4)
            {
                int posSec = mp4.IsFull ? Math.Clamp((int)_playPositionSec, 0, 3599) : 0;
                await PlayMp4OnTileAsync(tile, mp4, posSec);
                RefreshTileMp4Visual(tile, mp4);
                return;
            }
            if (profileSel.SelectedItem is not StreamProfile sp) return;
            tile.EventProfileUntilUs = 0;
            tile.ManualProfile = sp;
            await ReplayTileFromCacheAsync(tile);
        };
        return tile;
    }

    private CameraTile? EnsureCameraTile(int cam)
    {
        if (cam < 1 || cam > MaxCameraNumber || _isClosing) return null;
        if (_tiles.TryGetValue(cam, out var existing))
            return existing;

        if (_isClosing || IsDisposed || !IsHandleCreated) return null;
        if (InvokeRequired)
        {
            try
            {
                return Invoke(() => EnsureCameraTile(cam));
            }
            catch (ObjectDisposedException) { return null; }
            catch (InvalidOperationException) { return null; }
        }

        if (_isClosing || IsDisposed) return null;
        if (_tiles.TryGetValue(cam, out existing))
            return existing;

        var tile = CreateTile(cam);
        ApplyTileTheme(tile, ThemeManager.GetPalette(_settings.ThemeMode));
        _tiles[cam] = tile;
        EnsureAudioOption(cam);
        if (_zoomedCam is null)
            RebuildGridLayout();
        return tile;
    }

    private void RebuildGridLayout()
    {
        var orderedTiles = _tiles.OrderBy(kv => kv.Key).Select(kv => kv.Value).ToList();
        int count = Math.Max(1, orderedTiles.Count);
        int cols = (int)Math.Ceiling(Math.Sqrt(count));
        int rows = (int)Math.Ceiling((double)count / cols);

        _grid.SuspendLayout();
        _grid.Controls.Clear();
        _grid.ColumnCount = cols;
        _grid.RowCount = rows;
        _grid.ColumnStyles.Clear();
        _grid.RowStyles.Clear();

        bool useScroll = count > 16;
        _grid.AutoScroll = useScroll;
        float colPct = 100f / cols;
        float rowPct = 100f / rows;
        for (int c = 0; c < cols; c++)
            _grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, colPct));
        for (int r = 0; r < rows; r++)
            _grid.RowStyles.Add(useScroll ? new RowStyle(SizeType.Absolute, 210) : new RowStyle(SizeType.Percent, rowPct));

        for (int i = 0; i < orderedTiles.Count; i++)
        {
            var tile = orderedTiles[i];
            tile.ZoomButton.Text = Strings.Tile_Zoom;
            _grid.Controls.Add(tile.Container, i % cols, i / cols);
        }
        _grid.ResumeLayout();
    }

    private void EnsureAudioOption(int cam)
    {
        if (cam < 1 || !_knownAudioCams.TryAdd(cam, 0)) return;
        if (InvokeRequired)
            SafeBeginInvoke(() => AddAudioOptionOnUi(cam));
        else
            AddAudioOptionOnUi(cam);
    }

    private void AddAudioOptionOnUi(int cam)
    {
        if (IsDisposed) return;
        for (int i = 1; i < _cmbAudio.Items.Count; i++)
        {
            if (_cmbAudio.Items[i] is AudioOption existing && existing.Cam == cam)
                return;
        }
        int insertIdx = _cmbAudio.Items.Count;
        for (int i = 1; i < _cmbAudio.Items.Count; i++)
        {
            if (_cmbAudio.Items[i] is AudioOption existing && existing.Cam > cam)
            {
                insertIdx = i;
                break;
            }
        }
        _cmbAudio.Items.Insert(insertIdx, new AudioOption(cam, $"CAM {cam:D2}"));
    }

    private void ResetAudioOptions(bool preserveSelection)
    {
        int? prevCam = preserveSelection ? _selectedAudioCam : null;
        _knownAudioCams.Clear();
        _cmbAudio.Items.Clear();
        _cmbAudio.Items.Add(new AudioOption(null, Strings.Audio_Mute));
        for (int cam = 1; cam <= 4; cam++)
        {
            _knownAudioCams.TryAdd(cam, 0);
            _cmbAudio.Items.Add(new AudioOption(cam, $"CAM {cam:D2}"));
        }
        int selectedIdx = prevCam is int pc && pc >= 1 && pc <= 4 ? pc : 0;
        _cmbAudio.SelectedIndex = selectedIdx;
        if (selectedIdx == 0)
            _selectedAudioCam = null;
    }

    private void ResetDynamicCameras()
    {
        var extraCams = _tiles.Keys.Where(c => c > 4).ToList();
        if (extraCams.Count > 0)
        {
            _grid.SuspendLayout();
            foreach (int cam in extraCams)
            {
                if (_tiles.TryRemove(cam, out var tile))
                {
                    _grid.Controls.Remove(tile.Container);
                    DisposeTileStream(tile, resetKeyframeStats: true); // 釋放 Media / StreamMediaInput，避免洩漏
                    tile.Player.Dispose();
                    tile.Container.Dispose();
                    tile.ReplayGate.Dispose();
                }
            }
            _grid.ResumeLayout();
        }
        if (extraCams.Count > 0 || _zoomedCam is not null)
            SetZoom(null);
        ResetAudioOptions(preserveSelection: true);
    }

    private void SetZoom(int? cam)
    {
        if (cam is int targetCam && _tiles.TryGetValue(targetCam, out var targetTile))
        {
            _zoomedCam = targetCam;
            _soloZoomCam = targetCam;
            _btnGrid.Enabled = true;
            _grid.SuspendLayout();
            _grid.AutoScroll = false;
            _grid.Controls.Clear();
            _grid.ColumnCount = 1;
            _grid.RowCount = 1;
            _grid.ColumnStyles.Clear();
            _grid.RowStyles.Clear();
            _grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            _grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            targetTile.ZoomButton.Text = Strings.Tile_BackToGrid;
            _grid.Controls.Add(targetTile.Container, 0, 0);
            _grid.ResumeLayout();
        }
        else
        {
            _zoomedCam = null;
            _soloZoomCam = 0;
            _btnGrid.Enabled = false;
            RebuildGridLayout();
        }
        ApplySoloZoomPlaybackState();
        RefreshControlStates();
        ObserveBackground(SwitchCachedStreamsForPolicyAsync());
    }

    private void ApplySoloZoomPlaybackState()
    {
        _soloZoomEnabled = _chkSoloZoom.Checked;
        bool solo = _soloZoomEnabled && _zoomedCam is not null;
        bool isCached = _selectedHour is long hourUnix && _cachedHourUnix == hourUnix && _cachedComplete && _cachedPackets.Count > 0;
        foreach (var tile in _tiles.Values)
        {
            if (tile.Stream is null)
            {
                tile.SoloPaused = false;
                continue;
            }
            if (!solo && tile.SoloPaused)
            {
                tile.SoloPaused = false;
                if (!isCached)
                {
                    DisposeTileStream(tile, resetKeyframeStats: false);
                    continue;
                }
            }
            tile.SoloPaused = solo && tile.Camera != _zoomedCam;
            bool shouldPause = _isPaused || tile.SoloPaused;
            tile.Player.SetPause(shouldPause);
        }
    }

    private async Task OnStreamPolicyChangedAsync()
    {
        _streamPolicyIndex = _cmbStreamPolicy.SelectedIndex;
        foreach (var tile in _tiles.Values)
            tile.ManualProfile = null;
        await SwitchCachedStreamsForPolicyAsync();
    }

    private StreamProfile? SelectPreferredProfile(CameraTile tile)
    {
        List<StreamProfile> ordered;
        lock (tile.DiscoveredProfiles)
        {
            if (tile.ManualProfile is { } manual && tile.DiscoveredProfiles.Contains(manual))
                return manual;
            if (tile.DiscoveredProfiles.Count == 0)
                return null;

            ordered = tile.DiscoveredProfiles
                .OrderBy(p => p.PixelArea)
                .ThenBy(p => p.Codec == VideoCodec.H264 ? 0 : 1)
                .ToList();
        }

        int policy = _streamPolicyIndex;
        if (policy == 1) return ordered[^1];
        if (policy == 2) return ordered[0];
        return _soloZoomCam == tile.Camera ? ordered[^1] : ordered[0];
    }

    private async Task SwitchCachedStreamsForPolicyAsync()
    {
        if (_selectedHour is not long hourUnix || _cachedHourUnix != hourUnix || !_cachedComplete || _cachedPackets.Count == 0)
            return;

        var tasks = new List<Task>();
        foreach (var tile in _tiles.Values)
        {
            if (_soloZoomEnabled && _zoomedCam is int z && tile.Camera != z) continue;
            var preferred = SelectPreferredProfile(tile);
            if (preferred is not null && (tile.ActiveProfile != preferred || tile.Stream is null))
                tasks.Add(ReplayTileFromCacheAsync(tile));
        }
        if (tasks.Count > 0)
            await Task.WhenAll(tasks);
    }
}
