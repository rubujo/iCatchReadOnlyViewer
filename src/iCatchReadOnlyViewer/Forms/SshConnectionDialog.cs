namespace iCatchReadOnlyViewer;

public sealed partial class SshConnectionDialog : Form
{
    private static string NewProfilePlaceholder => Strings.Ssh_NewProfilePlaceholder;
    private readonly Control _owner;
    private readonly AppSettings _settings;
    private SshDiskSource? _probedSource;
    private CancellationTokenSource? _probeCts;

    public SshDiskSource? SelectedSource { get; private set; }

    public SshConnectionDialog(Control owner, AppSettings settings)
    {
        _owner = owner;
        _settings = settings;
        InitializeComponent();
        _cmbAuthMode.Items.AddRange([Strings.Auth_Auto, Strings.Auth_Key, Strings.Auth_Password]);

        SetDestinationFields(settings.LastSshTarget);
        _cmbAuthMode.SelectedIndex = 0;

        RefreshProfilesCombo();
        if (!string.IsNullOrWhiteSpace(settings.LastSshTarget) &&
            settings.GetSavedSshSecret(settings.LastSshTarget) is { Length: > 0 } savedLastPwd)
        {
            _txtPassword.Text = savedLastPwd;
            _chkRememberPwd.Checked = true;
        }
        UpdateAuthControls();

        _cmbProfiles.SelectedIndexChanged += (_, _) => OnProfileSelected();
        _btnSaveProfile.Click += (_, _) => SaveCurrentProfile();
        _btnDeleteProfile.Click += (_, _) => DeleteSelectedProfile();
        _cmbAuthMode.SelectedIndexChanged += (_, _) => UpdateAuthControls();
        _chkShowPwd.CheckedChanged += (_, _) => _txtPassword.UseSystemPasswordChar = !_chkShowPwd.Checked;
        _btnBrowseKey.Click += (_, _) => BrowsePrivateKey();
        FormClosing += (_, _) => _probeCts?.Cancel();
        _btnProbe.Click += async (_, _) => await ProbeDisksAsync();
        _cmbDisks.SelectedIndexChanged += (_, _) =>
        {
            if (_cmbDisks.SelectedItem is RemoteDiskInfo d)
            {
                _txtDev.Text = d.DevicePath;
                _txtModel.Text = d.Model;
            }
        };
        _txtDev.TextChanged += (_, _) => UpdateOkEnabled();
        _txtTarget.TextChanged += (_, _) => UpdateOkEnabled();
        _txtUser.TextChanged += (_, _) => UpdateOkEnabled();
        _btnOk.Click += async (_, _) => await ConfirmSelectionAsync();

        Disposed += (_, _) => ReleaseResources();

        var palette = ThemeManager.ApplyTheme(this);
        _lblHint.ForeColor = palette.TextMuted;
    }

    private void SetDestinationFields(string? raw)
    {
        string s = (raw ?? "").Trim();
        if (s.StartsWith("ssh://", StringComparison.OrdinalIgnoreCase))
            s = s[6..];
        int at = s.LastIndexOf('@');
        if (at > 0)
        {
            _txtUser.Text = s[..at];
            _txtTarget.Text = s[(at + 1)..];
        }
        else
        {
            _txtUser.Text = "";
            _txtTarget.Text = s;
        }
    }

    private string ComposeDestination()
    {
        string host = _txtTarget.Text.Trim();
        if (host.StartsWith("ssh://", StringComparison.OrdinalIgnoreCase))
            host = host[6..];
        if (string.IsNullOrWhiteSpace(host)) return "";
        if (host.Contains('@')) return host;
        string user = string.IsNullOrWhiteSpace(_txtUser.Text) ? "root" : _txtUser.Text.Trim();
        return $"{user}@{host}";
    }

    private SshAuthMode SelectedAuthMode => _cmbAuthMode.SelectedIndex switch
    {
        1 => SshAuthMode.PrivateKey,
        2 => SshAuthMode.Password,
        _ => SshAuthMode.Auto
    };

    private void UpdateOkEnabled()
    {
        bool ready = !string.IsNullOrWhiteSpace(ComposeDestination()) && !string.IsNullOrWhiteSpace(_txtDev.Text);
        _btnOk.Enabled = ready;
        AcceptButton = ready ? _btnOk : _btnProbe;
    }

    private void UpdateAuthControls()
    {
        var mode = SelectedAuthMode;
        bool allowKey = mode != SshAuthMode.Password;
        _txtKeyPath.Enabled = allowKey;
        _btnBrowseKey.Enabled = allowKey;
        _txtPassword.PlaceholderText = mode switch
        {
            SshAuthMode.PrivateKey => Strings.Ssh_PassHintKey,
            SshAuthMode.Password => Strings.Ssh_PassHintPassword,
            _ => Strings.Ssh_PassHintAuto
        };
    }

    private void RefreshProfilesCombo(string? selectName = null)
    {
        _cmbProfiles.Items.Clear();
        _cmbProfiles.Items.Add(NewProfilePlaceholder);
        foreach (var p in _settings.SshProfiles)
            _cmbProfiles.Items.Add(p);

        if (!string.IsNullOrEmpty(selectName))
        {
            int idx = _settings.SshProfiles.FindIndex(p => string.Equals(p.Name, selectName, StringComparison.OrdinalIgnoreCase));
            _cmbProfiles.SelectedIndex = idx >= 0 ? idx + 1 : 0;
        }
        else
        {
            _cmbProfiles.SelectedIndex = 0;
        }
        _btnDeleteProfile.Enabled = _cmbProfiles.SelectedItem is SshProfile;
    }

    private void OnProfileSelected()
    {
        if (_cmbProfiles.SelectedItem is not SshProfile p)
        {
            _btnDeleteProfile.Enabled = false;
            _txtUser.Text = "";
            _txtTarget.Text = "";
            _cmbAuthMode.SelectedIndex = 0;
            _txtKeyPath.Text = "";
            _txtPassword.Text = "";
            _chkRememberPwd.Checked = false;
            _txtDev.Text = "";
            _txtModel.Text = "";
            UpdateAuthControls();
            UpdateOkEnabled();
            return;
        }

        _btnDeleteProfile.Enabled = true;
        SetDestinationFields(p.Destination);
        _cmbAuthMode.SelectedIndex = (int)p.AuthMode is >= 0 and <= 2 ? (int)p.AuthMode : 0;
        _txtKeyPath.Text = p.PrivateKeyPath;
        if (!string.IsNullOrEmpty(p.ProtectedPasswordBase64))
        {
            _txtPassword.Text = SshSecretProtector.Unprotect(p.ProtectedPasswordBase64);
            _chkRememberPwd.Checked = !string.IsNullOrEmpty(_txtPassword.Text);
        }
        else
        {
            _txtPassword.Text = "";
            _chkRememberPwd.Checked = false;
        }
        _txtDev.Text = p.DevicePath;
        _txtModel.Text = p.ExpectedModel;
        UpdateAuthControls();
        UpdateOkEnabled();
    }

    private void SaveCurrentProfile()
    {
        string target = ComposeDestination();
        if (string.IsNullOrWhiteSpace(target))
        {
            MessageBox.Show(this, Strings.Ssh_HostBeforeSave, Strings.Common_Notice, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        string defaultName = _cmbProfiles.SelectedItem is SshProfile existing ? existing.Name : target;
        string? name = PromptProfileName(defaultName);
        if (string.IsNullOrWhiteSpace(name)) return;
        name = name.Trim();

        string protectedPwd = _chkRememberPwd.Checked && !string.IsNullOrEmpty(_txtPassword.Text)
            ? SshSecretProtector.Protect(_txtPassword.Text)
            : "";

        var profile = new SshProfile
        {
            Name = name,
            Destination = target,
            AuthMode = SelectedAuthMode,
            PrivateKeyPath = _txtKeyPath.Text.Trim(),
            ProtectedPasswordBase64 = protectedPwd,
            DevicePath = _txtDev.Text.Trim(),
            ExpectedModel = _txtModel.Text.Trim()
        };

        int existingIdx = _settings.SshProfiles.FindIndex(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
        if (existingIdx >= 0)
            _settings.SshProfiles[existingIdx] = profile;
        else
            _settings.SshProfiles.Add(profile);

        _settings.Save();
        RefreshProfilesCombo(name);
    }

    private void DeleteSelectedProfile()
    {
        if (_cmbProfiles.SelectedItem is not SshProfile p) return;
        _settings.SshProfiles.Remove(p);
        _settings.Save();
        RefreshProfilesCombo();
        OnProfileSelected();
    }

    private string? PromptProfileName(string initialName)
    {
        using var dlg = new ProfileNameDialog(initialName);
        return dlg.ShowDialog(this) == DialogResult.OK ? dlg.ProfileName : null;
    }

    private void BrowsePrivateKey()
    {
        string sshDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".ssh");
        using var dlg = new OpenFileDialog
        {
            Title = Strings.Ssh_ChooseKeyTitle,
            Filter = Strings.Ssh_KeyFilter,
            InitialDirectory = Directory.Exists(sshDir) ? sshDir : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
        };
        if (dlg.ShowDialog(this) == DialogResult.OK)
            _txtKeyPath.Text = dlg.FileName;
    }

    private async Task ProbeDisksAsync()
    {
        string target = ComposeDestination();
        if (string.IsNullOrWhiteSpace(target))
        {
            MessageBox.Show(this, Strings.Ssh_HostRequired, Strings.Common_Notice, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var authMode = SelectedAuthMode;
        string keyPath = _txtKeyPath.Text.Trim();
        string? password = string.IsNullOrEmpty(_txtPassword.Text) ? null : _txtPassword.Text;

        _cmbProfiles.Enabled = false;
        _btnSaveProfile.Enabled = false;
        _btnDeleteProfile.Enabled = false;
        _txtUser.Enabled = false;
        _txtTarget.Enabled = false;
        _cmbAuthMode.Enabled = false;
        _txtKeyPath.Enabled = false;
        _btnBrowseKey.Enabled = false;
        _txtPassword.Enabled = false;
        _chkShowPwd.Enabled = false;
        _chkRememberPwd.Enabled = false;
        _cmbDisks.Enabled = false;
        _txtDev.Enabled = false;
        _txtModel.Enabled = false;
        _btnProbe.Enabled = false;
        _btnOk.Enabled = false;
        _lblHint.Text = Strings.Ssh_Detecting;
        _probeCts?.Cancel();
        _probeCts?.Dispose();
        _probeCts = new CancellationTokenSource();
        var ct = _probeCts.Token;
        try
        {
            _probedSource?.Dispose();
            _probedSource = new SshDiskSource(this, target, "", "", authMode, keyPath, password, _settings);
            var disks = await _probedSource.ListDisksAsync(ct);
            if (IsDisposed || Disposing || ct.IsCancellationRequested) return;
            _cmbDisks.Items.Clear();
            foreach (var d in disks) _cmbDisks.Items.Add(d);
            ListFit.FitDropDown(_cmbDisks);
            if (disks.Count > 0)
            {
                int roIdx = disks.FindIndex(d => d.IsReadOnly);
                _cmbDisks.SelectedIndex = roIdx >= 0 ? roIdx : 0;
                _lblHint.Text = Loc.F(Strings.Ssh_DetectDone, disks.Count);
            }
            else
            {
                _lblHint.Text = Strings.Ssh_NoDisks;
            }
        }
        catch (OperationCanceledException)
        {
            _probedSource?.Dispose();
            _probedSource = null;
            if (!IsDisposed && !Disposing)
                _lblHint.Text = Strings.Ssh_ConnectCancelled;
        }
        catch (Exception ex)
        {
            _probedSource?.Dispose();
            _probedSource = null;
            if (IsDisposed || Disposing || ct.IsCancellationRequested) return;
            _lblHint.Text = Strings.Ssh_DetectFailed;
            MessageBox.Show(this, ex.Message, Strings.Ssh_ConnectFailedTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            if (!IsDisposed && !Disposing)
            {
                _cmbProfiles.Enabled = true;
                _btnSaveProfile.Enabled = true;
                _btnDeleteProfile.Enabled = _cmbProfiles.SelectedItem is SshProfile;
                _txtUser.Enabled = true;
                _txtTarget.Enabled = true;
                _cmbAuthMode.Enabled = true;
                _txtPassword.Enabled = true;
                _chkShowPwd.Enabled = true;
                _chkRememberPwd.Enabled = true;
                _cmbDisks.Enabled = true;
                _txtDev.Enabled = true;
                _txtModel.Enabled = true;
                _btnProbe.Enabled = true;
                UpdateAuthControls();
                UpdateOkEnabled();
            }
        }
    }

    private async Task ConfirmSelectionAsync()
    {
        string target = ComposeDestination();
        string dev = _txtDev.Text.Trim();
        string model = _txtModel.Text.Trim();
        if (string.IsNullOrWhiteSpace(target) || string.IsNullOrWhiteSpace(dev)) return;

        var authMode = SelectedAuthMode;
        string keyPath = _txtKeyPath.Text.Trim();
        string? password = string.IsNullOrEmpty(_txtPassword.Text) ? null : _txtPassword.Text;

        if (_chkRememberPwd.Checked && !string.IsNullOrEmpty(password))
            _settings.SetSavedSshSecret(target, password);
        else if (!_chkRememberPwd.Checked)
            _settings.SetSavedSshSecret(target, null);

        SshDiskSource? sourceToUse = null;
        if (_probedSource is not null &&
            string.Equals(_probedSource.Destination, target, StringComparison.Ordinal) &&
            _probedSource.AuthMode == authMode &&
            string.Equals(_probedSource.PrivateKeyPath ?? "", keyPath, StringComparison.OrdinalIgnoreCase))
        {
            _probedSource.SetOwner(_owner);
            _probedSource.SetTarget(dev, model);
            sourceToUse = _probedSource;
        }

        if (_cmbDisks.SelectedItem is RemoteDiskInfo disk &&
            string.Equals(disk.DevicePath, dev, StringComparison.Ordinal) &&
            !disk.IsReadOnly)
        {
            var ans = MessageBox.Show(this,
                Loc.F(Strings.Ssh_SetRoPrompt, disk.DevicePath, disk.Model),
                Strings.Ssh_SetRoTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (ans != DialogResult.Yes)
                return;

            _btnOk.Enabled = false;
            _btnProbe.Enabled = false;
            _lblHint.Text = Loc.F(Strings.Ssh_SettingRo, dev);
            try
            {
                var roHelper = sourceToUse ?? new SshDiskSource(this, target, dev, model, authMode, keyPath, password, _settings);
                try
                {
                    await roHelper.SetDeviceReadOnlyAsync(dev, CancellationToken.None);
                }
                finally
                {
                    if (!ReferenceEquals(roHelper, sourceToUse))
                        roHelper.Dispose();
                }
            }
            catch (Exception ex)
            {
                if (!IsDisposed && !Disposing)
                {
                    _lblHint.Text = Strings.Ssh_SetRoFailedHint;
                    MessageBox.Show(this, ex.Message, Strings.Ssh_SetRoFailedTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    _btnProbe.Enabled = true;
                    UpdateOkEnabled();
                }
                return;
            }
        }

        if (sourceToUse is not null)
        {
            SelectedSource = sourceToUse;
            _probedSource = null;
        }
        else
        {
            SelectedSource = new SshDiskSource(_owner, target, dev, model, authMode, keyPath, password, _settings);
        }
        DialogResult = DialogResult.OK;
        Close();
    }

    private void ReleaseResources()
    {
        _probeCts?.Cancel();
        _probeCts?.Dispose();
        _probedSource?.Dispose();
    }
}
