namespace iCatchReadOnlyViewer;

/// <summary>匯出單一小時 MP4 前的選項對話框（時間範圍、封裝模式、磁碟使用率上限）。</summary>
public sealed partial class ExportOptionsDialog : Form
{
    private readonly AppSettings _settings;
    private readonly int _currentSec;
    private readonly string _hintPath;

    public ExportOptionsDialog(HourEntry entry, int currentSec, AppSettings settings)
    {
        _settings = settings;
        _currentSec = Math.Clamp(currentSec, 0, 3599);

        InitializeComponent();
        Text = Loc.F(Strings.Export_OptionsTitle, entry.TaipeiTime);
        _btn5m.Text = Loc.F(Strings.Export_FiveMinFromCurrent, _currentSec / 60, _currentSec % 60);
        _numDiskLimit.Value = Math.Clamp(settings.MaxDiskUsagePercent, 10, 100);

        _hintPath = !string.IsNullOrWhiteSpace(settings.LastExportDir) ? settings.LastExportDir! : Path.GetTempPath();
        var palette = ThemeManager.ApplyTheme(this, settings.ThemeMode);
        UpdateDiskHint(palette);

        _btn5m.Click += (_, _) =>
        {
            // 目前位置在最後一秒時，s0 + 1 會大於上限 3599，Math.Clamp 會丟 ArgumentException；先把起點限制在 3598。
            int s0 = Math.Min(_currentSec, 3598);
            int s1 = Math.Clamp(s0 + 300, s0 + 1, 3599);
            _txtStart.Text = FormatMmSs(s0);
            _txtEnd.Text = FormatMmSs(s1);
        };
        _btnFull.Click += (_, _) => { _txtStart.Text = "00:00"; _txtEnd.Text = "59:59"; };
        _numDiskLimit.ValueChanged += (_, _) => UpdateDiskHint(ThemeManager.GetPalette(settings.ThemeMode));
        FormClosing += OnFormClosing;
    }

    public int StartSec { get; private set; }
    public int EndSec { get; private set; }
    public bool FastCopy => _chkCopy.Checked;
    public bool IncludeAudio => !_chkNoAudio.Checked;
    public bool IncludeLowFps => _chkIncludeLowFps.Checked;

    private static string FormatMmSs(int sec) => $"{sec / 60:D2}:{sec % 60:D2}";

    private void UpdateDiskHint(ThemePalette palette)
    {
        var (msg, warn, recPct) = MainForm.InspectDestinationDisk(_hintPath, (int)_numDiskLimit.Value);
        _lblDiskHint.Text = Loc.F(Strings.Export_DiskHintRecommended, msg, recPct);
        _lblDiskHint.ForeColor = warn ? palette.WarningFore : palette.TextMuted;
    }

    private static bool TryParseMmSs(string text, out int seconds)
    {
        seconds = 0;
        var parts = text.Trim().Split(':');
        if (parts.Length != 2 ||
            !int.TryParse(parts[0], out int m) || !int.TryParse(parts[1], out int s) ||
            m is < 0 or > 59 || s is < 0 or > 59)
            return false;
        seconds = m * 60 + s;
        return true;
    }

    /// <summary>驗證輸入；格式錯誤時留在對話框內提示，而不是丟出例外。</summary>
    private void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        if (DialogResult != DialogResult.OK) return;

        if (!TryParseMmSs(_txtStart.Text, out int start) || !TryParseMmSs(_txtEnd.Text, out int end))
        {
            MessageBox.Show(this, Strings.Export_TimeFormatInvalid, Strings.Common_FormatError, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            e.Cancel = true;
            return;
        }
        if (start >= end)
        {
            MessageBox.Show(this, Strings.Export_EndMustBeAfterStart, Strings.Export_RangeError, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            e.Cancel = true;
            return;
        }

        StartSec = start;
        EndSec = end;
        _settings.MaxDiskUsagePercent = (int)_numDiskLimit.Value;
        _settings.Save();
    }
}
