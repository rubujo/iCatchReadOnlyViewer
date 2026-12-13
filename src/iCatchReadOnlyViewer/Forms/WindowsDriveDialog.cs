namespace iCatchReadOnlyViewer;

public sealed partial class WindowsDriveDialog : Form
{
    private CancellationTokenSource? _probeCts;

    public WindowsPhysicalDiskSource? SelectedSource { get; private set; }

    public WindowsDriveDialog()
    {
        InitializeComponent();

        bool isAdmin = WindowsPhysicalDiskSource.IsAdministrator();
        _lblInfo.Text = isAdmin
            ? Strings.WinDlg_Pick
            : Strings.WinDlg_NotAdmin;

        var palette = ThemeManager.ApplyTheme(this);
        if (!isAdmin) _lblInfo.ForeColor = palette.WarningFore;

        _listBox.SelectedIndexChanged += (_, _) => _btnOk.Enabled = _listBox.SelectedItem is WindowsDriveInfo;
        _listBox.DoubleClick += (_, _) => ConfirmSelection();
        _btnOk.Click += (_, _) => ConfirmSelection();
        _btnRefresh.Click += async (_, _) => await RefreshDrivesAsync();
        Shown += async (_, _) => await RefreshDrivesAsync();
        FormClosing += (_, _) =>
        {
            _probeCts?.Cancel();
            _probeCts?.Dispose();
            _probeCts = null;
        };
    }

    private async Task RefreshDrivesAsync()
    {
        _probeCts?.Cancel();
        _probeCts?.Dispose();
        var cts = new CancellationTokenSource();
        _probeCts = cts;
        var ct = cts.Token;

        _btnRefresh.Enabled = _btnOk.Enabled = false;
        _listBox.Items.Clear();
        _listBox.Items.Add(Strings.WinDlg_Detecting);
        try
        {
            var drives = await WindowsPhysicalDiskSource.ListDrivesAsync(ct);
            if (IsDisposed || Disposing || ct.IsCancellationRequested) return;
            _listBox.Items.Clear();
            foreach (var d in drives) _listBox.Items.Add(d);
            ListFit.FitHorizontal(_listBox);
            if (_listBox.Items.Count > 0) _listBox.SelectedIndex = 0;
            else _listBox.Items.Add(Strings.WinDlg_None);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            if (IsDisposed || Disposing || ct.IsCancellationRequested) return;
            _listBox.Items.Clear();
            MessageBox.Show(this, ex.Message, Strings.WinDlg_DetectFailedTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            if (!IsDisposed && !Disposing)
                _btnRefresh.Enabled = true;
        }
    }

    private void ConfirmSelection()
    {
        if (_listBox.SelectedItem is not WindowsDriveInfo info) return;
        try
        {
            SelectedSource = new WindowsPhysicalDiskSource(info.DeviceId, info.Model, info.SizeBytes);
        }
        catch (ArgumentException ex)
        {
            MessageBox.Show(this, ex.Message, Strings.WinDlg_DetectFailedTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        DialogResult = DialogResult.OK;
        Close();
    }
}
