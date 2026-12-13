namespace iCatchReadOnlyViewer;

/// <summary>FFmpeg 路徑設定：顯示目前實際使用的 ffmpeg、可指定自訂路徑、測試與還原為自動偵測。</summary>
public sealed partial class FfmpegSettingsDialog : Form
{
    private readonly AppSettings _settings;
    private CancellationTokenSource? _testCts;

    public FfmpegSettingsDialog(AppSettings settings)
    {
        _settings = settings;
        InitializeComponent();
        _txtPath.Text = settings.FfmpegPath ?? "";
        _btnBrowse.Click += (_, _) => Browse();
        _btnTest.Click += async (_, _) => await TestAsync();
        _btnAuto.Click += (_, _) => { _txtPath.Text = ""; RefreshResolved(); };
        _txtPath.TextChanged += (_, _) => RefreshResolved();
        _btnOk.Click += (_, e) => OnOk();
        FormClosed += (_, _) => { _testCts?.Cancel(); _testCts?.Dispose(); };
        ThemeManager.ApplyTheme(this, settings.ThemeMode);
        RefreshResolved();
    }

    private void Browse()
    {
        using var ofd = new OpenFileDialog { Filter = "FFmpeg|ffmpeg.exe|Executable|*.exe", Title = Strings.Ffmpeg_ChooseExe };
        string cur = _txtPath.Text.Trim();
        try { if (cur.Length > 0 && Directory.Exists(Path.GetDirectoryName(cur))) ofd.InitialDirectory = Path.GetDirectoryName(cur); }
        catch (ArgumentException) { }
        if (ofd.ShowDialog(this) == DialogResult.OK) _txtPath.Text = ofd.FileName;
    }

    private (string? Path, FfmpegSource Source) Current() => FfmpegLocator.Resolve(_txtPath.Text.Trim());

    private void RefreshResolved()
    {
        var (path, source) = Current();
        string custom = _txtPath.Text.Trim();
        _lblResolved.Text = path is null
            ? Strings.FfmpegSet_NotFound
            : Loc.F(Strings.FfmpegSet_Using, path, SourceName(source));
        _lblStatus.Text = custom.Length > 0 && !File.Exists(custom) ? Strings.FfmpegSet_CustomMissing : "";
        _btnTest.Enabled = path is not null;
    }

    private static string SourceName(FfmpegSource s) => s switch
    {
        FfmpegSource.Configured => Strings.FfmpegSet_SrcConfigured,
        FfmpegSource.AppFolder => Strings.FfmpegSet_SrcAppFolder,
        FfmpegSource.PathEnv => Strings.FfmpegSet_SrcPath,
        FfmpegSource.Winget => Strings.FfmpegSet_SrcWinget,
        _ => ""
    };

    private async Task TestAsync()
    {
        var (path, _) = Current();
        if (path is null) return;
        _testCts?.Cancel();
        _testCts = new CancellationTokenSource();
        var ct = _testCts.Token;
        _btnTest.Enabled = false;
        _lblStatus.Text = Strings.FfmpegSet_Testing;
        var (line, err) = await FfmpegLocator.TestAsync(path, ct);
        if (IsDisposed || ct.IsCancellationRequested) return;
        _lblStatus.Text = line is not null ? Loc.F(Strings.FfmpegSet_TestOk, line) : Loc.F(Strings.FfmpegSet_TestFail, err ?? "");
        _btnTest.Enabled = true;
    }

    private void OnOk()
    {
        string custom = _txtPath.Text.Trim();
        if (custom.Length > 0 && !File.Exists(custom))
        {
            MessageBox.Show(this, Strings.FfmpegSet_CustomMissing, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            DialogResult = DialogResult.None;
            return;
        }
        _settings.FfmpegPath = custom.Length == 0 ? null : custom;
        _settings.Save();
    }
}
