#nullable disable
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace iCatchReadOnlyViewer;

partial class SshConnectionDialog
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    private void InitializeComponent()
    {
        var resources = new System.ComponentModel.ComponentResourceManager(typeof(SshConnectionDialog));
        _bodyPanel = new Panel();
        _grpStep2 = new GroupBox();
        _tblStep2 = new TableLayoutPanel();
        _lblDisks = new Label();
        _cmbDisks = new ComboBox();
        _lblDev = new Label();
        _txtDev = new TextBox();
        _lblModel = new Label();
        _txtModel = new TextBox();
        _grpStep1 = new GroupBox();
        _tblStep1 = new TableLayoutPanel();
        _lblProfile = new Label();
        _cmbProfiles = new ComboBox();
        _profileActions = new FlowLayoutPanel();
        _btnSaveProfile = new Button();
        _btnDeleteProfile = new Button();
        _lblHost = new Label();
        _hostUserPanel = new TableLayoutPanel();
        _lblUser = new Label();
        _txtUser = new TextBox();
        _txtTarget = new TextBox();
        _btnProbe = new Button();
        _lblAuth = new Label();
        _cmbAuthMode = new ComboBox();
        _lblKey = new Label();
        _txtKeyPath = new TextBox();
        _btnBrowseKey = new Button();
        _lblPwd = new Label();
        _txtPassword = new TextBox();
        _pwdOptionsPanel = new FlowLayoutPanel();
        _chkShowPwd = new CheckBox();
        _chkRememberPwd = new CheckBox();
        _lblHint = new Label();
        _bottomBar = new FlowLayoutPanel();
        _btnCancel = new Button();
        _btnOk = new Button();
        _bodyPanel.SuspendLayout();
        _grpStep2.SuspendLayout();
        _tblStep2.SuspendLayout();
        _grpStep1.SuspendLayout();
        _tblStep1.SuspendLayout();
        _profileActions.SuspendLayout();
        _hostUserPanel.SuspendLayout();
        _pwdOptionsPanel.SuspendLayout();
        _bottomBar.SuspendLayout();
        SuspendLayout();
        // 
        // _bodyPanel
        // 
        _bodyPanel.AutoScroll = true;
        _bodyPanel.Controls.Add(_grpStep2);
        _bodyPanel.Controls.Add(_grpStep1);
        _bodyPanel.Dock = DockStyle.Fill;
        _bodyPanel.Location = new Point(12, 37);
        _bodyPanel.Margin = new Padding(3, 3, 3, 3);
        _bodyPanel.Name = "_bodyPanel";
        _bodyPanel.Size = new Size(690, 384);
        _bodyPanel.TabIndex = 0;
        // 
        // _grpStep2
        // 
        _grpStep2.AutoSize = true;
        _grpStep2.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _grpStep2.Controls.Add(_tblStep2);
        _grpStep2.Dock = DockStyle.Top;
        _grpStep2.Location = new Point(0, 207);
        _grpStep2.Margin = new Padding(3, 3, 3, 3);
        _grpStep2.Name = "_grpStep2";
        _grpStep2.Padding = new Padding(6, 4, 6, 6);
        _grpStep2.Size = new Size(690, 128);
        _grpStep2.TabIndex = 1;
        _grpStep2.TabStop = false;
        resources.ApplyResources(_grpStep2, "_grpStep2");
        // 
        // _tblStep2
        // 
        _tblStep2.AutoSize = true;
        _tblStep2.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _tblStep2.ColumnCount = 3;
        _tblStep2.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125F));
        _tblStep2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _tblStep2.ColumnStyles.Add(new ColumnStyle());
        _tblStep2.Controls.Add(_lblDisks, 0, 0);
        _tblStep2.Controls.Add(_cmbDisks, 1, 0);
        _tblStep2.Controls.Add(_lblDev, 0, 1);
        _tblStep2.Controls.Add(_txtDev, 1, 1);
        _tblStep2.Controls.Add(_lblModel, 0, 2);
        _tblStep2.Controls.Add(_txtModel, 1, 2);
        _tblStep2.Dock = DockStyle.Top;
        _tblStep2.Location = new Point(6, 20);
        _tblStep2.Margin = new Padding(3, 3, 3, 3);
        _tblStep2.Name = "_tblStep2";
        _tblStep2.Padding = new Padding(6, 4, 6, 4);
        _tblStep2.RowCount = 3;
        _tblStep2.RowStyles.Add(new RowStyle());
        _tblStep2.RowStyles.Add(new RowStyle());
        _tblStep2.RowStyles.Add(new RowStyle());
        _tblStep2.Size = new Size(677, 102);
        _tblStep2.TabIndex = 0;
        // 
        // _lblDisks
        // 
        _lblDisks.Anchor = AnchorStyles.Left;
        _lblDisks.AutoSize = true;
        _lblDisks.Location = new Point(6, 12);
        _lblDisks.Margin = new Padding(0, 0, 4, 0);
        _lblDisks.Name = "_lblDisks";
        _lblDisks.Size = new Size(82, 15);
        _lblDisks.TabIndex = 0;
        resources.ApplyResources(_lblDisks, "_lblDisks");
        // 
        // _cmbDisks
        // 
        _tblStep2.SetColumnSpan(_cmbDisks, 2);
        _cmbDisks.Dock = DockStyle.Fill;
        _cmbDisks.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbDisks.FormattingEnabled = true;
        _cmbDisks.Location = new Point(134, 9);
        _cmbDisks.Margin = new Padding(3, 5, 3, 5);
        _cmbDisks.Name = "_cmbDisks";
        _cmbDisks.Size = new Size(533, 22);
        _cmbDisks.TabIndex = 1;
        // 
        // _lblDev
        // 
        _lblDev.Anchor = AnchorStyles.Left;
        _lblDev.AutoSize = true;
        _lblDev.Location = new Point(6, 43);
        _lblDev.Margin = new Padding(0, 0, 4, 0);
        _lblDev.Name = "_lblDev";
        _lblDev.Size = new Size(58, 15);
        _lblDev.TabIndex = 2;
        resources.ApplyResources(_lblDev, "_lblDev");
        // 
        // _txtDev
        // 
        _tblStep2.SetColumnSpan(_txtDev, 2);
        _txtDev.Dock = DockStyle.Fill;
        _txtDev.Location = new Point(134, 40);
        _txtDev.Margin = new Padding(3, 5, 3, 5);
        _txtDev.Name = "_txtDev";
        resources.ApplyResources(_txtDev, "_txtDev");
        _txtDev.Size = new Size(533, 22);
        _txtDev.TabIndex = 3;
        // 
        // _lblModel
        // 
        _lblModel.Anchor = AnchorStyles.Left;
        _lblModel.AutoSize = true;
        _lblModel.Location = new Point(6, 74);
        _lblModel.Margin = new Padding(0, 0, 4, 0);
        _lblModel.Name = "_lblModel";
        _lblModel.Size = new Size(58, 15);
        _lblModel.TabIndex = 4;
        resources.ApplyResources(_lblModel, "_lblModel");
        // 
        // _txtModel
        // 
        _tblStep2.SetColumnSpan(_txtModel, 2);
        _txtModel.Dock = DockStyle.Fill;
        _txtModel.Location = new Point(134, 71);
        _txtModel.Margin = new Padding(3, 5, 3, 5);
        _txtModel.Name = "_txtModel";
        resources.ApplyResources(_txtModel, "_txtModel");
        _txtModel.Size = new Size(533, 22);
        _txtModel.TabIndex = 5;
        // 
        // _grpStep1
        // 
        _grpStep1.AutoSize = true;
        _grpStep1.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _grpStep1.Controls.Add(_tblStep1);
        _grpStep1.Dock = DockStyle.Top;
        _grpStep1.Location = new Point(0, 0);
        _grpStep1.Margin = new Padding(0, 0, 0, 8);
        _grpStep1.Name = "_grpStep1";
        _grpStep1.Padding = new Padding(6, 4, 6, 6);
        _grpStep1.Size = new Size(690, 207);
        _grpStep1.TabIndex = 0;
        _grpStep1.TabStop = false;
        resources.ApplyResources(_grpStep1, "_grpStep1");
        // 
        // _tblStep1
        // 
        _tblStep1.AutoSize = true;
        _tblStep1.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _tblStep1.ColumnCount = 3;
        _tblStep1.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125F));
        _tblStep1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _tblStep1.ColumnStyles.Add(new ColumnStyle());
        _tblStep1.Controls.Add(_lblProfile, 0, 0);
        _tblStep1.Controls.Add(_cmbProfiles, 1, 0);
        _tblStep1.Controls.Add(_profileActions, 2, 0);
        _tblStep1.Controls.Add(_lblHost, 0, 1);
        _tblStep1.Controls.Add(_hostUserPanel, 1, 1);
        _tblStep1.Controls.Add(_btnProbe, 2, 1);
        _tblStep1.Controls.Add(_lblAuth, 0, 2);
        _tblStep1.Controls.Add(_cmbAuthMode, 1, 2);
        _tblStep1.Controls.Add(_lblKey, 0, 3);
        _tblStep1.Controls.Add(_txtKeyPath, 1, 3);
        _tblStep1.Controls.Add(_btnBrowseKey, 2, 3);
        _tblStep1.Controls.Add(_lblPwd, 0, 4);
        _tblStep1.Controls.Add(_txtPassword, 1, 4);
        _tblStep1.Controls.Add(_pwdOptionsPanel, 2, 4);
        _tblStep1.Dock = DockStyle.Top;
        _tblStep1.Location = new Point(6, 20);
        _tblStep1.Margin = new Padding(3, 3, 3, 3);
        _tblStep1.Name = "_tblStep1";
        _tblStep1.Padding = new Padding(6, 4, 6, 4);
        _tblStep1.RowCount = 5;
        _tblStep1.RowStyles.Add(new RowStyle());
        _tblStep1.RowStyles.Add(new RowStyle());
        _tblStep1.RowStyles.Add(new RowStyle());
        _tblStep1.RowStyles.Add(new RowStyle());
        _tblStep1.RowStyles.Add(new RowStyle());
        _tblStep1.Size = new Size(677, 181);
        _tblStep1.TabIndex = 0;
        // 
        // _lblProfile
        // 
        _lblProfile.Anchor = AnchorStyles.Left;
        _lblProfile.AutoSize = true;
        _lblProfile.Location = new Point(6, 14);
        _lblProfile.Margin = new Padding(0, 0, 4, 0);
        _lblProfile.Name = "_lblProfile";
        _lblProfile.Size = new Size(46, 15);
        _lblProfile.TabIndex = 0;
        resources.ApplyResources(_lblProfile, "_lblProfile");
        // 
        // _cmbProfiles
        // 
        _cmbProfiles.Dock = DockStyle.Fill;
        _cmbProfiles.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbProfiles.FormattingEnabled = true;
        _cmbProfiles.Location = new Point(134, 9);
        _cmbProfiles.Margin = new Padding(3, 5, 3, 5);
        _cmbProfiles.Name = "_cmbProfiles";
        _cmbProfiles.Size = new Size(302, 22);
        _cmbProfiles.TabIndex = 1;
        // 
        // _profileActions
        // 
        _profileActions.AutoSize = true;
        _profileActions.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _profileActions.Controls.Add(_btnSaveProfile);
        _profileActions.Controls.Add(_btnDeleteProfile);
        _profileActions.Location = new Point(440, 4);
        _profileActions.Margin = new Padding(0);
        _profileActions.Name = "_profileActions";
        _profileActions.Size = new Size(160, 37);
        _profileActions.TabIndex = 2;
        _profileActions.WrapContents = false;
        // 
        // _btnSaveProfile
        // 
        _btnSaveProfile.AutoSize = true;
        _btnSaveProfile.Location = new Point(3, 4);
        _btnSaveProfile.Margin = new Padding(3, 4, 3, 4);
        _btnSaveProfile.Name = "_btnSaveProfile";
        _btnSaveProfile.Size = new Size(75, 29);
        _btnSaveProfile.TabIndex = 0;
        resources.ApplyResources(_btnSaveProfile, "_btnSaveProfile");
        _btnSaveProfile.UseVisualStyleBackColor = true;
        // 
        // _btnDeleteProfile
        // 
        _btnDeleteProfile.AutoSize = true;
        _btnDeleteProfile.Enabled = false;
        _btnDeleteProfile.Location = new Point(85, 4);
        _btnDeleteProfile.Margin = new Padding(3, 4, 0, 4);
        _btnDeleteProfile.Name = "_btnDeleteProfile";
        _btnDeleteProfile.Size = new Size(75, 29);
        _btnDeleteProfile.TabIndex = 1;
        resources.ApplyResources(_btnDeleteProfile, "_btnDeleteProfile");
        _btnDeleteProfile.UseVisualStyleBackColor = true;
        // 
        // _lblHost
        // 
        _lblHost.Anchor = AnchorStyles.Left;
        _lblHost.AutoSize = true;
        _lblHost.Location = new Point(6, 51);
        _lblHost.Margin = new Padding(0, 0, 4, 0);
        _lblHost.Name = "_lblHost";
        _lblHost.Size = new Size(60, 15);
        _lblHost.TabIndex = 3;
        resources.ApplyResources(_lblHost, "_lblHost");
        // 
        // _hostUserPanel
        // 
        _hostUserPanel.AutoSize = true;
        _hostUserPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _hostUserPanel.ColumnCount = 3;
        _hostUserPanel.ColumnStyles.Add(new ColumnStyle());
        _hostUserPanel.ColumnStyles.Add(new ColumnStyle());
        _hostUserPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _hostUserPanel.Controls.Add(_lblUser, 0, 0);
        _hostUserPanel.Controls.Add(_txtUser, 1, 0);
        _hostUserPanel.Controls.Add(_txtTarget, 2, 0);
        _hostUserPanel.Dock = DockStyle.Fill;
        _hostUserPanel.Location = new Point(131, 41);
        _hostUserPanel.Margin = new Padding(0);
        _hostUserPanel.Name = "_hostUserPanel";
        _hostUserPanel.RowCount = 1;
        _hostUserPanel.RowStyles.Add(new RowStyle());
        _hostUserPanel.Size = new Size(309, 37);
        _hostUserPanel.TabIndex = 4;
        // 
        // _lblUser
        // 
        _lblUser.Anchor = AnchorStyles.Left;
        _lblUser.AutoSize = true;
        _lblUser.Location = new Point(0, 10);
        _lblUser.Margin = new Padding(0, 0, 4, 0);
        _lblUser.Name = "_lblUser";
        _lblUser.Size = new Size(34, 15);
        _lblUser.TabIndex = 0;
        resources.ApplyResources(_lblUser, "_lblUser");
        // 
        // _txtUser
        // 
        _txtUser.Location = new Point(41, 5);
        _txtUser.Margin = new Padding(3, 5, 6, 5);
        _txtUser.Name = "_txtUser";
        _txtUser.PlaceholderText = "root";
        _txtUser.Size = new Size(105, 22);
        _txtUser.TabIndex = 1;
        // 
        // _txtTarget
        // 
        _txtTarget.Dock = DockStyle.Fill;
        _txtTarget.Location = new Point(154, 5);
        _txtTarget.Margin = new Padding(3, 5, 3, 5);
        _txtTarget.Name = "_txtTarget";
        resources.ApplyResources(_txtTarget, "_txtTarget");
        _txtTarget.Size = new Size(151, 22);
        _txtTarget.TabIndex = 2;
        // 
        // _btnProbe
        // 
        _btnProbe.AutoSize = true;
        _btnProbe.Location = new Point(443, 45);
        _btnProbe.Margin = new Padding(3, 4, 0, 4);
        _btnProbe.Name = "_btnProbe";
        _btnProbe.Size = new Size(153, 29);
        _btnProbe.TabIndex = 5;
        resources.ApplyResources(_btnProbe, "_btnProbe");
        _btnProbe.UseVisualStyleBackColor = true;
        // 
        // _lblAuth
        // 
        _lblAuth.Anchor = AnchorStyles.Left;
        _lblAuth.AutoSize = true;
        _lblAuth.Location = new Point(6, 86);
        _lblAuth.Margin = new Padding(0, 0, 4, 0);
        _lblAuth.Name = "_lblAuth";
        _lblAuth.Size = new Size(58, 15);
        _lblAuth.TabIndex = 6;
        resources.ApplyResources(_lblAuth, "_lblAuth");
        // 
        // _cmbAuthMode
        // 
        _tblStep1.SetColumnSpan(_cmbAuthMode, 2);
        _cmbAuthMode.Dock = DockStyle.Fill;
        _cmbAuthMode.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbAuthMode.FormattingEnabled = true;
        _cmbAuthMode.Location = new Point(134, 82);
        _cmbAuthMode.Margin = new Padding(3, 5, 3, 5);
        _cmbAuthMode.Name = "_cmbAuthMode";
        _cmbAuthMode.Size = new Size(533, 22);
        _cmbAuthMode.TabIndex = 7;
        // 
        // _lblKey
        // 
        _lblKey.Anchor = AnchorStyles.Left;
        _lblKey.AutoSize = true;
        _lblKey.Location = new Point(6, 119);
        _lblKey.Margin = new Padding(0, 0, 4, 0);
        _lblKey.Name = "_lblKey";
        _lblKey.Size = new Size(58, 15);
        _lblKey.TabIndex = 8;
        resources.ApplyResources(_lblKey, "_lblKey");
        // 
        // _txtKeyPath
        // 
        _txtKeyPath.Dock = DockStyle.Fill;
        _txtKeyPath.Location = new Point(134, 114);
        _txtKeyPath.Margin = new Padding(3, 5, 3, 5);
        _txtKeyPath.Name = "_txtKeyPath";
        resources.ApplyResources(_txtKeyPath, "_txtKeyPath");
        _txtKeyPath.Size = new Size(302, 22);
        _txtKeyPath.TabIndex = 9;
        // 
        // _btnBrowseKey
        // 
        _btnBrowseKey.AutoSize = true;
        _btnBrowseKey.Location = new Point(443, 113);
        _btnBrowseKey.Margin = new Padding(3, 4, 0, 4);
        _btnBrowseKey.Name = "_btnBrowseKey";
        _btnBrowseKey.Size = new Size(75, 29);
        _btnBrowseKey.TabIndex = 10;
        resources.ApplyResources(_btnBrowseKey, "_btnBrowseKey");
        _btnBrowseKey.UseVisualStyleBackColor = true;
        // 
        // _lblPwd
        // 
        _lblPwd.Anchor = AnchorStyles.Left;
        _lblPwd.AutoSize = true;
        _lblPwd.Location = new Point(6, 154);
        _lblPwd.Margin = new Padding(0, 0, 4, 0);
        _lblPwd.Name = "_lblPwd";
        _lblPwd.Size = new Size(93, 15);
        _lblPwd.TabIndex = 11;
        resources.ApplyResources(_lblPwd, "_lblPwd");
        // 
        // _txtPassword
        // 
        _txtPassword.Dock = DockStyle.Fill;
        _txtPassword.Location = new Point(134, 150);
        _txtPassword.Margin = new Padding(3, 5, 3, 5);
        _txtPassword.Name = "_txtPassword";
        _txtPassword.Size = new Size(302, 22);
        _txtPassword.TabIndex = 12;
        _txtPassword.UseSystemPasswordChar = true;
        // 
        // _pwdOptionsPanel
        // 
        _pwdOptionsPanel.AutoSize = true;
        _pwdOptionsPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _pwdOptionsPanel.Controls.Add(_chkShowPwd);
        _pwdOptionsPanel.Controls.Add(_chkRememberPwd);
        _pwdOptionsPanel.Location = new Point(440, 146);
        _pwdOptionsPanel.Margin = new Padding(0);
        _pwdOptionsPanel.Name = "_pwdOptionsPanel";
        _pwdOptionsPanel.Size = new Size(230, 29);
        _pwdOptionsPanel.TabIndex = 13;
        _pwdOptionsPanel.WrapContents = false;
        // 
        // _chkShowPwd
        // 
        _chkShowPwd.Anchor = AnchorStyles.Left;
        _chkShowPwd.AutoSize = true;
        _chkShowPwd.Location = new Point(4, 6);
        _chkShowPwd.Margin = new Padding(4, 6, 4, 4);
        _chkShowPwd.Name = "_chkShowPwd";
        _chkShowPwd.Size = new Size(49, 18);
        _chkShowPwd.TabIndex = 0;
        resources.ApplyResources(_chkShowPwd, "_chkShowPwd");
        _chkShowPwd.UseVisualStyleBackColor = true;
        // 
        // _chkRememberPwd
        // 
        _chkRememberPwd.Anchor = AnchorStyles.Left;
        _chkRememberPwd.AutoSize = true;
        _chkRememberPwd.Location = new Point(61, 6);
        _chkRememberPwd.Margin = new Padding(4, 6, 0, 4);
        _chkRememberPwd.Name = "_chkRememberPwd";
        _chkRememberPwd.Size = new Size(170, 18);
        _chkRememberPwd.TabIndex = 1;
        resources.ApplyResources(_chkRememberPwd, "_chkRememberPwd");
        _chkRememberPwd.UseVisualStyleBackColor = true;
        // 
        // _lblHint
        // 
        _lblHint.AutoSize = true;
        _lblHint.Dock = DockStyle.Top;
        _lblHint.Location = new Point(12, 12);
        _lblHint.Margin = new Padding(3, 0, 3, 0);
        _lblHint.MaximumSize = new Size(688, 0);
        _lblHint.Name = "_lblHint";
        _lblHint.Padding = new Padding(0, 2, 0, 8);
        _lblHint.Size = new Size(486, 25);
        _lblHint.TabIndex = 1;
        resources.ApplyResources(_lblHint, "_lblHint");
        // 
        // _bottomBar
        // 
        _bottomBar.AutoSize = true;
        _bottomBar.Controls.Add(_btnCancel);
        _bottomBar.Controls.Add(_btnOk);
        _bottomBar.Dock = DockStyle.Bottom;
        _bottomBar.FlowDirection = FlowDirection.RightToLeft;
        _bottomBar.Location = new Point(12, 421);
        _bottomBar.Margin = new Padding(3, 3, 3, 3);
        _bottomBar.Name = "_bottomBar";
        _bottomBar.Padding = new Padding(0, 8, 0, 0);
        _bottomBar.Size = new Size(690, 43);
        _bottomBar.TabIndex = 2;
        // 
        // _btnCancel
        // 
        _btnCancel.AutoSize = true;
        _btnCancel.DialogResult = DialogResult.Cancel;
        _btnCancel.Location = new Point(611, 11);
        _btnCancel.Margin = new Padding(3, 3, 3, 3);
        _btnCancel.Name = "_btnCancel";
        _btnCancel.Size = new Size(75, 29);
        _btnCancel.TabIndex = 0;
        resources.ApplyResources(_btnCancel, "_btnCancel");
        _btnCancel.UseVisualStyleBackColor = true;
        // 
        // _btnOk
        // 
        _btnOk.AutoSize = true;
        _btnOk.Enabled = false;
        _btnOk.Location = new Point(465, 11);
        _btnOk.Margin = new Padding(3, 3, 3, 3);
        _btnOk.Name = "_btnOk";
        _btnOk.Size = new Size(140, 29);
        _btnOk.TabIndex = 1;
        resources.ApplyResources(_btnOk, "_btnOk");
        _btnOk.UseVisualStyleBackColor = true;
        // 
        // SshConnectionDialog
        // 
        AcceptButton = _btnProbe;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = _btnCancel;
        ClientSize = new Size(712, 468);
        Controls.Add(_bodyPanel);
        Controls.Add(_lblHint);
        Controls.Add(_bottomBar);
        Margin = new Padding(3, 3, 3, 3);
        MinimumSize = new Size(620, 480);
        Name = "SshConnectionDialog";
        Padding = new Padding(12, 12, 12, 12);
        StartPosition = FormStartPosition.CenterParent;
        resources.ApplyResources(this, "$this");
        _bodyPanel.ResumeLayout(false);
        _bodyPanel.PerformLayout();
        _grpStep2.ResumeLayout(false);
        _grpStep2.PerformLayout();
        _tblStep2.ResumeLayout(false);
        _tblStep2.PerformLayout();
        _grpStep1.ResumeLayout(false);
        _grpStep1.PerformLayout();
        _tblStep1.ResumeLayout(false);
        _tblStep1.PerformLayout();
        _profileActions.ResumeLayout(false);
        _profileActions.PerformLayout();
        _hostUserPanel.ResumeLayout(false);
        _hostUserPanel.PerformLayout();
        _pwdOptionsPanel.ResumeLayout(false);
        _pwdOptionsPanel.PerformLayout();
        _bottomBar.ResumeLayout(false);
        _bottomBar.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Panel _bodyPanel;
    private GroupBox _grpStep2;
    private TableLayoutPanel _tblStep2;
    private Label _lblDisks;
    private ComboBox _cmbDisks;
    private Label _lblDev;
    private TextBox _txtDev;
    private Label _lblModel;
    private TextBox _txtModel;
    private GroupBox _grpStep1;
    private TableLayoutPanel _tblStep1;
    private Label _lblProfile;
    private ComboBox _cmbProfiles;
    private FlowLayoutPanel _profileActions;
    private Button _btnSaveProfile;
    private Button _btnDeleteProfile;
    private Label _lblHost;
    private TableLayoutPanel _hostUserPanel;
    private Label _lblUser;
    private TextBox _txtUser;
    private TextBox _txtTarget;
    private Button _btnProbe;
    private Label _lblAuth;
    private ComboBox _cmbAuthMode;
    private Label _lblKey;
    private TextBox _txtKeyPath;
    private Button _btnBrowseKey;
    private Label _lblPwd;
    private TextBox _txtPassword;
    private FlowLayoutPanel _pwdOptionsPanel;
    private CheckBox _chkShowPwd;
    private CheckBox _chkRememberPwd;
    private Label _lblHint;
    private FlowLayoutPanel _bottomBar;
    private Button _btnCancel;
    private Button _btnOk;
}
