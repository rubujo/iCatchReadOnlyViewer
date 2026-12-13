#nullable disable
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace iCatchReadOnlyViewer;

partial class MainForm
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
        var resources = new System.ComponentModel.ComponentResourceManager(typeof(MainForm));
        components = new Container();
        _topBar = new FlowLayoutPanel();
        _btnOpenImg = new Button();
        _btnOpenMp4Dir = new Button();
        _btnWinDisk = new Button();
        _btnSshDisk = new Button();
        _btnDisconnect = new Button();
        _btnRecent = new Button();
        _lblSource = new Label();
        _btnScanGap = new Button();
        _btnCancelScan = new Button();
        _btnSaveIndex = new Button();
        _btnExport = new Button();
        _btnExportQueue = new Button();
        _btnStop = new Button();
        _btnGrid = new Button();
        _btnToggleSidebar = new Button();
        _btnFfmpeg = new Button();
        _pairTheme = new FlowLayoutPanel();
        _lblTheme = new Label();
        _cmbTheme = new ComboBox();
        _pairLanguage = new FlowLayoutPanel();
        _lblLanguage = new Label();
        _cmbLanguage = new ComboBox();
        _playbackBar = new FlowLayoutPanel();
        _lblJumpCaption = new Label();
        _dtpJump = new DateTimePicker();
        _btnJump = new Button();
        _btnPauseResume = new Button();
        _btnRewind = new Button();
        _btnFastForward = new Button();
        _pairRate = new FlowLayoutPanel();
        _lblRateCaption = new Label();
        _cmbRate = new ComboBox();
        _pairAudio = new FlowLayoutPanel();
        _lblAudioCaption = new Label();
        _cmbAudio = new ComboBox();
        _pairQuality = new FlowLayoutPanel();
        _lblQualityCaption = new Label();
        _cmbStreamPolicy = new ComboBox();
        _chkSoloZoom = new CheckBox();
        _seekGroup = new FlowLayoutPanel();
        _lblSeekCaption = new Label();
        _seekBar = new TrackBar();
        _lblClock = new Label();
        _leftPanel = new TableLayoutPanel();
        _calendarBox = new Panel();
        _calGrid = new TableLayoutPanel();
        _lblWeekday0 = new Label();
        _lblWeekday1 = new Label();
        _lblWeekday2 = new Label();
        _lblWeekday3 = new Label();
        _lblWeekday4 = new Label();
        _lblWeekday5 = new Label();
        _lblWeekday6 = new Label();
        _calDay0 = new Button();
        _calDay1 = new Button();
        _calDay2 = new Button();
        _calDay3 = new Button();
        _calDay4 = new Button();
        _calDay5 = new Button();
        _calDay6 = new Button();
        _calDay7 = new Button();
        _calDay8 = new Button();
        _calDay9 = new Button();
        _calDay10 = new Button();
        _calDay11 = new Button();
        _calDay12 = new Button();
        _calDay13 = new Button();
        _calDay14 = new Button();
        _calDay15 = new Button();
        _calDay16 = new Button();
        _calDay17 = new Button();
        _calDay18 = new Button();
        _calDay19 = new Button();
        _calDay20 = new Button();
        _calDay21 = new Button();
        _calDay22 = new Button();
        _calDay23 = new Button();
        _calDay24 = new Button();
        _calDay25 = new Button();
        _calDay26 = new Button();
        _calDay27 = new Button();
        _calDay28 = new Button();
        _calDay29 = new Button();
        _calDay30 = new Button();
        _calDay31 = new Button();
        _calDay32 = new Button();
        _calDay33 = new Button();
        _calDay34 = new Button();
        _calDay35 = new Button();
        _calDay36 = new Button();
        _calDay37 = new Button();
        _calDay38 = new Button();
        _calDay39 = new Button();
        _calDay40 = new Button();
        _calDay41 = new Button();
        _calNav = new TableLayoutPanel();
        _btnPrevMonth = new Button();
        _lblMonth = new Label();
        _btnNextMonth = new Button();
        _hoursPanel = new FlowLayoutPanel();
        _eventsPanel = new Panel();
        _eventsList = new ListBox();
        _lblEventsTitle = new Label();
        _grid = new TableLayoutPanel();
        _lblStatus = new Label();
        _recentMenu = new ContextMenuStrip(components);
        _clockTimer = new System.Windows.Forms.Timer(components);
        _topBar.SuspendLayout();
        _pairLanguage.SuspendLayout();
        _pairTheme.SuspendLayout();
        _playbackBar.SuspendLayout();
        _pairQuality.SuspendLayout();
        _pairAudio.SuspendLayout();
        _pairRate.SuspendLayout();
        _seekGroup.SuspendLayout();
        ((ISupportInitialize)_seekBar).BeginInit();
        _leftPanel.SuspendLayout();
        _calendarBox.SuspendLayout();
        _calGrid.SuspendLayout();
        _calNav.SuspendLayout();
        _eventsPanel.SuspendLayout();
        SuspendLayout();
        // 
        // _topBar
        // 
        _topBar.AutoSize = true;
        _topBar.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _topBar.Controls.Add(_btnOpenImg);
        _topBar.Controls.Add(_btnOpenMp4Dir);
        _topBar.Controls.Add(_btnWinDisk);
        _topBar.Controls.Add(_btnSshDisk);
        _topBar.Controls.Add(_btnDisconnect);
        _topBar.Controls.Add(_btnRecent);
        _topBar.Controls.Add(_lblSource);
        _topBar.Controls.Add(_btnScanGap);
        _topBar.Controls.Add(_btnCancelScan);
        _topBar.Controls.Add(_btnSaveIndex);
        _topBar.Controls.Add(_btnExport);
        _topBar.Controls.Add(_btnExportQueue);
        _topBar.Controls.Add(_btnStop);
        _topBar.Controls.Add(_btnGrid);
        _topBar.Controls.Add(_btnToggleSidebar);
        _topBar.Controls.Add(_btnFfmpeg);
        _topBar.Controls.Add(_pairTheme);
        _topBar.Controls.Add(_pairLanguage);
        _topBar.Dock = DockStyle.Top;
        _topBar.Location = new Point(0, 0);
        _topBar.Margin = new Padding(3);
        _topBar.Name = "_topBar";
        _topBar.Padding = new Padding(8, 6, 8, 6);
        _topBar.Size = new Size(1283, 83);
        _topBar.TabIndex = 0;
        // 
        // _btnOpenImg
        // 
        _btnOpenImg.AutoSize = true;
        _btnOpenImg.Location = new Point(11, 10);
        _btnOpenImg.Margin = new Padding(3);
        _btnOpenImg.Name = "_btnOpenImg";
        _btnOpenImg.Size = new Size(167, 29);
        _btnOpenImg.TabIndex = 0;
        resources.ApplyResources(_btnOpenImg, "_btnOpenImg");
        _btnOpenImg.UseVisualStyleBackColor = true;
        // 
        // _btnOpenMp4Dir
        // 
        _btnOpenMp4Dir.AutoSize = true;
        _btnOpenMp4Dir.Location = new Point(185, 10);
        _btnOpenMp4Dir.Margin = new Padding(3);
        _btnOpenMp4Dir.Name = "_btnOpenMp4Dir";
        _btnOpenMp4Dir.Size = new Size(143, 29);
        _btnOpenMp4Dir.TabIndex = 1;
        resources.ApplyResources(_btnOpenMp4Dir, "_btnOpenMp4Dir");
        _btnOpenMp4Dir.UseVisualStyleBackColor = true;
        // 
        // _btnWinDisk
        // 
        _btnWinDisk.AutoSize = true;
        _btnWinDisk.Location = new Point(334, 10);
        _btnWinDisk.Margin = new Padding(3);
        _btnWinDisk.Name = "_btnWinDisk";
        _btnWinDisk.Size = new Size(158, 29);
        _btnWinDisk.TabIndex = 2;
        resources.ApplyResources(_btnWinDisk, "_btnWinDisk");
        _btnWinDisk.UseVisualStyleBackColor = true;
        // 
        // _btnSshDisk
        // 
        _btnSshDisk.AutoSize = true;
        _btnSshDisk.Location = new Point(499, 10);
        _btnSshDisk.Margin = new Padding(3);
        _btnSshDisk.Name = "_btnSshDisk";
        _btnSshDisk.Size = new Size(121, 29);
        _btnSshDisk.TabIndex = 3;
        resources.ApplyResources(_btnSshDisk, "_btnSshDisk");
        _btnSshDisk.UseVisualStyleBackColor = true;
        // 
        // _btnDisconnect
        // 
        _btnDisconnect.AutoSize = true;
        _btnDisconnect.Enabled = false;
        _btnDisconnect.Location = new Point(626, 10);
        _btnDisconnect.Margin = new Padding(3);
        _btnDisconnect.Name = "_btnDisconnect";
        _btnDisconnect.Size = new Size(79, 29);
        _btnDisconnect.TabIndex = 4;
        resources.ApplyResources(_btnDisconnect, "_btnDisconnect");
        _btnDisconnect.UseVisualStyleBackColor = true;
        // 
        // _btnRecent
        // 
        _btnRecent.AutoSize = true;
        _btnRecent.Location = new Point(712, 10);
        _btnRecent.Margin = new Padding(3);
        _btnRecent.Name = "_btnRecent";
        _btnRecent.Size = new Size(92, 29);
        _btnRecent.TabIndex = 5;
        resources.ApplyResources(_btnRecent, "_btnRecent");
        _btnRecent.UseVisualStyleBackColor = true;
        // 
        // _lblSource
        // 
        resources.ApplyResources(_lblSource, "_lblSource");
        _lblSource.AutoSize = true;
        _lblSource.BackColor = Color.FromArgb(38, 43, 52);
        _lblSource.BorderStyle = BorderStyle.FixedSingle;
        _lblSource.ForeColor = Color.FromArgb(180, 190, 205);
        _lblSource.Location = new Point(811, 10);
        _lblSource.Margin = new Padding(4, 3, 6, 3);
        _lblSource.Name = "_lblSource";
        _lblSource.Padding = new Padding(8, 5, 8, 5);
        _lblSource.Size = new Size(85, 26);
        _lblSource.TabIndex = 6;
        // 
        // _btnScanGap
        // 
        _btnScanGap.AutoSize = true;
        _btnScanGap.Enabled = false;
        _btnScanGap.Location = new Point(906, 10);
        _btnScanGap.Margin = new Padding(3);
        _btnScanGap.Name = "_btnScanGap";
        _btnScanGap.Size = new Size(124, 29);
        _btnScanGap.TabIndex = 7;
        resources.ApplyResources(_btnScanGap, "_btnScanGap");
        _btnScanGap.UseVisualStyleBackColor = true;
        // 
        // _btnCancelScan
        // 
        _btnCancelScan.AutoSize = true;
        _btnCancelScan.Enabled = false;
        _btnCancelScan.Location = new Point(1036, 10);
        _btnCancelScan.Margin = new Padding(3);
        _btnCancelScan.Name = "_btnCancelScan";
        _btnCancelScan.Size = new Size(79, 29);
        _btnCancelScan.TabIndex = 8;
        resources.ApplyResources(_btnCancelScan, "_btnCancelScan");
        _btnCancelScan.UseVisualStyleBackColor = true;
        // 
        // _btnSaveIndex
        // 
        _btnSaveIndex.AutoSize = true;
        _btnSaveIndex.Enabled = false;
        _btnSaveIndex.Location = new Point(11, 45);
        _btnSaveIndex.Margin = new Padding(3);
        _btnSaveIndex.Name = "_btnSaveIndex";
        _btnSaveIndex.Size = new Size(152, 29);
        _btnSaveIndex.TabIndex = 9;
        resources.ApplyResources(_btnSaveIndex, "_btnSaveIndex");
        _btnSaveIndex.UseVisualStyleBackColor = true;
        // 
        // _btnExport
        // 
        _btnExport.AutoSize = true;
        _btnExport.Enabled = false;
        _btnExport.Location = new Point(170, 45);
        _btnExport.Margin = new Padding(3);
        _btnExport.Name = "_btnExport";
        _btnExport.Size = new Size(130, 29);
        _btnExport.TabIndex = 10;
        resources.ApplyResources(_btnExport, "_btnExport");
        _btnExport.UseVisualStyleBackColor = true;
        // 
        // _btnExportQueue
        // 
        _btnExportQueue.AutoSize = true;
        _btnExportQueue.Enabled = false;
        _btnExportQueue.Location = new Point(306, 45);
        _btnExportQueue.Margin = new Padding(3);
        _btnExportQueue.Name = "_btnExportQueue";
        _btnExportQueue.Size = new Size(88, 29);
        _btnExportQueue.TabIndex = 11;
        resources.ApplyResources(_btnExportQueue, "_btnExportQueue");
        _btnExportQueue.UseVisualStyleBackColor = true;
        // 
        // _btnStop
        // 
        _btnStop.AutoSize = true;
        _btnStop.Enabled = false;
        _btnStop.Location = new Point(400, 45);
        _btnStop.Margin = new Padding(3);
        _btnStop.Name = "_btnStop";
        _btnStop.Size = new Size(79, 29);
        _btnStop.TabIndex = 12;
        resources.ApplyResources(_btnStop, "_btnStop");
        _btnStop.UseVisualStyleBackColor = true;
        // 
        // _btnGrid
        // 
        _btnGrid.AutoSize = true;
        _btnGrid.Enabled = false;
        _btnGrid.Location = new Point(486, 45);
        _btnGrid.Margin = new Padding(3);
        _btnGrid.Name = "_btnGrid";
        _btnGrid.Size = new Size(84, 29);
        _btnGrid.TabIndex = 13;
        resources.ApplyResources(_btnGrid, "_btnGrid");
        _btnGrid.UseVisualStyleBackColor = true;
        // 
        // _btnToggleSidebar
        // 
        _btnToggleSidebar.AutoSize = true;
        _btnToggleSidebar.Location = new Point(576, 45);
        _btnToggleSidebar.Margin = new Padding(3);
        _btnToggleSidebar.Name = "_btnToggleSidebar";
        _btnToggleSidebar.Size = new Size(79, 29);
        _btnToggleSidebar.TabIndex = 14;
        resources.ApplyResources(_btnToggleSidebar, "_btnToggleSidebar");
        _btnToggleSidebar.UseVisualStyleBackColor = true;
        // 
        // _btnFfmpeg
        // 
        _btnFfmpeg.AutoSize = true;
        _btnFfmpeg.Margin = new Padding(3);
        _btnFfmpeg.Name = "_btnFfmpeg";
        _btnFfmpeg.Size = new Size(110, 29);
        _btnFfmpeg.TabIndex = 16;
        resources.ApplyResources(_btnFfmpeg, "_btnFfmpeg");
        _btnFfmpeg.UseVisualStyleBackColor = true;
        // 
        // _pairTheme
        // 
        _pairTheme.AutoSize = true;
        _pairTheme.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _pairTheme.Controls.Add(_lblTheme);
        _pairTheme.Controls.Add(_cmbTheme);
        _pairTheme.Margin = new Padding(0);
        _pairTheme.Name = "_pairTheme";
        _pairTheme.TabIndex = 15;
        _pairTheme.WrapContents = false;
        // 
        // _lblTheme
        // 
        _lblTheme.AutoSize = true;
        _lblTheme.Location = new Point(666, 48);
        _lblTheme.Margin = new Padding(8, 6, 2, 0);
        _lblTheme.Name = "_lblTheme";
        _lblTheme.Size = new Size(34, 15);
        _lblTheme.TabIndex = 15;
        resources.ApplyResources(_lblTheme, "_lblTheme");
        // 
        // _cmbTheme
        // 
        resources.ApplyResources(_cmbTheme, "_cmbTheme");
        _cmbTheme.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbTheme.FormattingEnabled = true;
        _cmbTheme.Location = new Point(705, 45);
        _cmbTheme.Margin = new Padding(3);
        _cmbTheme.Name = "_cmbTheme";
        _cmbTheme.TabIndex = 16;
        // 
        // _pairLanguage
        // 
        _pairLanguage.AutoSize = true;
        _pairLanguage.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _pairLanguage.Controls.Add(_lblLanguage);
        _pairLanguage.Controls.Add(_cmbLanguage);
        _pairLanguage.Margin = new Padding(0);
        _pairLanguage.Name = "_pairLanguage";
        _pairLanguage.TabIndex = 17;
        _pairLanguage.WrapContents = false;
        // 
        // _lblLanguage
        // 
        resources.ApplyResources(_lblLanguage, "_lblLanguage");
        _lblLanguage.AutoSize = true;
        _lblLanguage.Location = new Point(806, 48);
        _lblLanguage.Margin = new Padding(8, 6, 2, 0);
        _lblLanguage.Name = "_lblLanguage";
        _lblLanguage.Size = new Size(34, 15);
        _lblLanguage.TabIndex = 17;
        // 
        // _cmbLanguage
        // 
        _cmbLanguage.AccessibleName = "Language";
        _cmbLanguage.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbLanguage.FormattingEnabled = true;
        _cmbLanguage.Location = new Point(844, 45);
        _cmbLanguage.Margin = new Padding(3);
        _cmbLanguage.Name = "_cmbLanguage";
        _cmbLanguage.TabIndex = 18;
        resources.ApplyResources(_cmbLanguage, "_cmbLanguage");
        // 
        // _playbackBar
        // 
        _playbackBar.AutoSize = true;
        _playbackBar.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _playbackBar.Controls.Add(_lblJumpCaption);
        _playbackBar.Controls.Add(_dtpJump);
        _playbackBar.Controls.Add(_btnJump);
        _playbackBar.Controls.Add(_btnPauseResume);
        _playbackBar.Controls.Add(_btnRewind);
        _playbackBar.Controls.Add(_btnFastForward);
        _playbackBar.Controls.Add(_pairRate);
        _playbackBar.Controls.Add(_pairAudio);
        _playbackBar.Controls.Add(_pairQuality);
        _playbackBar.Controls.Add(_chkSoloZoom);
        _playbackBar.Controls.Add(_seekGroup);
        _playbackBar.Dock = DockStyle.Top;
        _playbackBar.Location = new Point(0, 83);
        _playbackBar.Margin = new Padding(3);
        _playbackBar.Name = "_playbackBar";
        _playbackBar.Padding = new Padding(12, 4, 10, 6);
        _playbackBar.Size = new Size(1283, 82);
        _playbackBar.TabIndex = 1;
        // 
        // _lblJumpCaption
        // 
        _lblJumpCaption.AutoSize = true;
        _lblJumpCaption.Location = new Point(14, 10);
        _lblJumpCaption.Margin = new Padding(2, 6, 4, 0);
        _lblJumpCaption.Name = "_lblJumpCaption";
        _lblJumpCaption.Size = new Size(58, 15);
        _lblJumpCaption.TabIndex = 0;
        resources.ApplyResources(_lblJumpCaption, "_lblJumpCaption");
        // 
        // _dtpJump
        // 
        resources.ApplyResources(_dtpJump, "_dtpJump");
        _dtpJump.CustomFormat = "yyyy-MM-dd HH:mm:ss";
        _dtpJump.Format = DateTimePickerFormat.Custom;
        _dtpJump.Location = new Point(78, 7);
        _dtpJump.Margin = new Padding(3);
        _dtpJump.Name = "_dtpJump";
        _dtpJump.Size = new Size(175, 22);
        _dtpJump.TabIndex = 1;
        // 
        // _btnJump
        // 
        _btnJump.AutoSize = true;
        _btnJump.Enabled = false;
        _btnJump.Location = new Point(259, 7);
        _btnJump.Margin = new Padding(3);
        _btnJump.Name = "_btnJump";
        _btnJump.Size = new Size(79, 29);
        _btnJump.TabIndex = 2;
        resources.ApplyResources(_btnJump, "_btnJump");
        _btnJump.UseVisualStyleBackColor = true;
        // 
        // _btnPauseResume
        // 
        _btnPauseResume.AutoSize = true;
        _btnPauseResume.Enabled = false;
        _btnPauseResume.Location = new Point(345, 7);
        _btnPauseResume.Margin = new Padding(3);
        _btnPauseResume.Name = "_btnPauseResume";
        _btnPauseResume.Size = new Size(79, 29);
        _btnPauseResume.TabIndex = 3;
        resources.ApplyResources(_btnPauseResume, "_btnPauseResume");
        _btnPauseResume.UseVisualStyleBackColor = true;
        // 
        // _btnRewind
        // 
        _btnRewind.AutoSize = true;
        _btnRewind.Enabled = false;
        _btnRewind.Location = new Point(430, 7);
        _btnRewind.Margin = new Padding(3);
        _btnRewind.Name = "_btnRewind";
        _btnRewind.Size = new Size(76, 29);
        _btnRewind.TabIndex = 4;
        _btnRewind.Text = "<< -10s";
        _btnRewind.UseVisualStyleBackColor = true;
        // 
        // _btnFastForward
        // 
        _btnFastForward.AutoSize = true;
        _btnFastForward.Enabled = false;
        _btnFastForward.Location = new Point(513, 7);
        _btnFastForward.Margin = new Padding(3);
        _btnFastForward.Name = "_btnFastForward";
        _btnFastForward.Size = new Size(81, 29);
        _btnFastForward.TabIndex = 5;
        _btnFastForward.Text = "+10s >>";
        _btnFastForward.UseVisualStyleBackColor = true;
        // 
        // _pairRate
        // 
        _pairRate.AutoSize = true;
        _pairRate.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _pairRate.Controls.Add(_lblRateCaption);
        _pairRate.Controls.Add(_cmbRate);
        _pairRate.Margin = new Padding(0);
        _pairRate.Name = "_pairRate";
        _pairRate.TabIndex = 6;
        _pairRate.WrapContents = false;
        // 
        // _lblRateCaption
        // 
        _lblRateCaption.AutoSize = true;
        _lblRateCaption.Location = new Point(603, 10);
        _lblRateCaption.Margin = new Padding(6, 6, 2, 0);
        _lblRateCaption.Name = "_lblRateCaption";
        _lblRateCaption.Size = new Size(34, 15);
        _lblRateCaption.TabIndex = 6;
        resources.ApplyResources(_lblRateCaption, "_lblRateCaption");
        // 
        // _cmbRate
        // 
        resources.ApplyResources(_cmbRate, "_cmbRate");
        _cmbRate.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbRate.FormattingEnabled = true;
        _cmbRate.Items.AddRange(new object[] { "0.5x", "1x", "2x", "4x", "8x", "16x", "32x" });
        _cmbRate.Location = new Point(642, 7);
        _cmbRate.Margin = new Padding(3);
        _cmbRate.Name = "_cmbRate";
        _cmbRate.Size = new Size(68, 22);
        _cmbRate.TabIndex = 7;
        // 
        // _pairAudio
        // 
        _pairAudio.AutoSize = true;
        _pairAudio.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _pairAudio.Controls.Add(_lblAudioCaption);
        _pairAudio.Controls.Add(_cmbAudio);
        _pairAudio.Margin = new Padding(0);
        _pairAudio.Name = "_pairAudio";
        _pairAudio.TabIndex = 8;
        _pairAudio.WrapContents = false;
        // 
        // _lblAudioCaption
        // 
        _lblAudioCaption.AutoSize = true;
        _lblAudioCaption.Location = new Point(718, 10);
        _lblAudioCaption.Margin = new Padding(6, 6, 2, 0);
        _lblAudioCaption.Name = "_lblAudioCaption";
        _lblAudioCaption.Size = new Size(34, 15);
        _lblAudioCaption.TabIndex = 8;
        resources.ApplyResources(_lblAudioCaption, "_lblAudioCaption");
        // 
        // _cmbAudio
        // 
        resources.ApplyResources(_cmbAudio, "_cmbAudio");
        _cmbAudio.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbAudio.FormattingEnabled = true;
        _cmbAudio.Location = new Point(757, 7);
        _cmbAudio.Margin = new Padding(3);
        _cmbAudio.Name = "_cmbAudio";
        _cmbAudio.Size = new Size(92, 22);
        _cmbAudio.TabIndex = 9;
        // 
        // _pairQuality
        // 
        _pairQuality.AutoSize = true;
        _pairQuality.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _pairQuality.Controls.Add(_lblQualityCaption);
        _pairQuality.Controls.Add(_cmbStreamPolicy);
        _pairQuality.Margin = new Padding(0);
        _pairQuality.Name = "_pairQuality";
        _pairQuality.TabIndex = 10;
        _pairQuality.WrapContents = false;
        // 
        // _lblQualityCaption
        // 
        _lblQualityCaption.AutoSize = true;
        _lblQualityCaption.Location = new Point(858, 10);
        _lblQualityCaption.Margin = new Padding(6, 6, 2, 0);
        _lblQualityCaption.Name = "_lblQualityCaption";
        _lblQualityCaption.Size = new Size(34, 15);
        _lblQualityCaption.TabIndex = 10;
        resources.ApplyResources(_lblQualityCaption, "_lblQualityCaption");
        // 
        // _cmbStreamPolicy
        // 
        resources.ApplyResources(_cmbStreamPolicy, "_cmbStreamPolicy");
        _cmbStreamPolicy.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbStreamPolicy.FormattingEnabled = true;
        _cmbStreamPolicy.Location = new Point(896, 7);
        _cmbStreamPolicy.Margin = new Padding(3);
        _cmbStreamPolicy.Name = "_cmbStreamPolicy";

        _cmbStreamPolicy.TabIndex = 11;
        resources.ApplyResources(_cmbStreamPolicy, "_cmbStreamPolicy");
        // 
        // _chkSoloZoom
        // 
        resources.ApplyResources(_chkSoloZoom, "_chkSoloZoom");
        _chkSoloZoom.AutoSize = true;
        _chkSoloZoom.Checked = true;
        _chkSoloZoom.CheckState = CheckState.Checked;
        _chkSoloZoom.Location = new Point(1091, 10);
        _chkSoloZoom.Margin = new Padding(8, 6, 4, 0);
        _chkSoloZoom.Name = "_chkSoloZoom";
        _chkSoloZoom.Size = new Size(97, 18);
        _chkSoloZoom.TabIndex = 12;
        _chkSoloZoom.UseVisualStyleBackColor = true;
        // 
        // _seekGroup
        // 
        _seekGroup.AutoSize = true;
        _seekGroup.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _seekGroup.Controls.Add(_lblSeekCaption);
        _seekGroup.Controls.Add(_seekBar);
        _seekGroup.Controls.Add(_lblClock);
        _seekGroup.Location = new Point(16, 41);
        _seekGroup.Margin = new Padding(4, 2, 0, 0);
        _seekGroup.Name = "_seekGroup";
        _seekGroup.Padding = new Padding(2, 0, 0, 0);
        _seekGroup.Size = new Size(495, 34);
        _seekGroup.TabIndex = 13;
        _seekGroup.WrapContents = false;
        // 
        // _lblSeekCaption
        // 
        _lblSeekCaption.AutoSize = true;
        _lblSeekCaption.Location = new Point(3, 6);
        _lblSeekCaption.Margin = new Padding(2, 6, 4, 0);
        _lblSeekCaption.Name = "_lblSeekCaption";
        _lblSeekCaption.Size = new Size(34, 15);
        _lblSeekCaption.TabIndex = 0;
        resources.ApplyResources(_lblSeekCaption, "_lblSeekCaption");
        // 
        // _seekBar
        // 
        resources.ApplyResources(_seekBar, "_seekBar");
        _seekBar.AutoSize = false;
        _seekBar.Enabled = false;
        _seekBar.Location = new Point(44, 3);
        _seekBar.Margin = new Padding(3);
        _seekBar.Maximum = 3599;
        _seekBar.Name = "_seekBar";
        _seekBar.Size = new Size(360, 28);
        _seekBar.TabIndex = 1;
        _seekBar.TickStyle = TickStyle.None;
        // 
        // _lblClock
        // 
        _lblClock.AutoSize = true;
        _lblClock.Font = new Font("Consolas", 10F, FontStyle.Bold);
        _lblClock.Location = new Point(411, 6);
        _lblClock.Margin = new Padding(4, 6, 4, 0);
        _lblClock.MinimumSize = new Size(80, 0);
        _lblClock.Name = "_lblClock";
        _lblClock.Size = new Size(80, 16);
        _lblClock.TabIndex = 2;
        _lblClock.Text = "--:--:--";
        _lblClock.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _leftPanel
        // 
        _leftPanel.AutoScroll = true;
        _leftPanel.AutoScrollMinSize = new Size(0, 460);
        _leftPanel.ColumnCount = 1;
        _leftPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _leftPanel.Controls.Add(_calendarBox, 0, 0);
        _leftPanel.Controls.Add(_hoursPanel, 0, 1);
        _leftPanel.Controls.Add(_eventsPanel, 0, 2);
        _leftPanel.Dock = DockStyle.Left;
        _leftPanel.Location = new Point(0, 165);
        _leftPanel.Margin = new Padding(3);
        _leftPanel.Name = "_leftPanel";
        _leftPanel.Padding = new Padding(8);
        _leftPanel.RowCount = 3;
        _leftPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 255F));
        _leftPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 55F));
        _leftPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 45F));
        _leftPanel.Size = new Size(290, 507);
        _leftPanel.TabIndex = 2;
        // 
        // _calendarBox
        // 
        _calendarBox.Controls.Add(_calGrid);
        _calendarBox.Controls.Add(_calNav);
        _calendarBox.Dock = DockStyle.Top;
        _calendarBox.Location = new Point(11, 11);
        _calendarBox.Margin = new Padding(3);
        _calendarBox.Name = "_calendarBox";
        _calendarBox.Size = new Size(267, 249);
        _calendarBox.TabIndex = 0;
        // 
        // _calGrid
        // 
        _calGrid.ColumnCount = 7;
        _calGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.2857141F));
        _calGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.2857141F));
        _calGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.2857141F));
        _calGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.2857141F));
        _calGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.2857141F));
        _calGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.2857141F));
        _calGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.2857141F));
        _calGrid.Controls.Add(_lblWeekday0, 0, 0);
        _calGrid.Controls.Add(_lblWeekday1, 1, 0);
        _calGrid.Controls.Add(_lblWeekday2, 2, 0);
        _calGrid.Controls.Add(_lblWeekday3, 3, 0);
        _calGrid.Controls.Add(_lblWeekday4, 4, 0);
        _calGrid.Controls.Add(_lblWeekday5, 5, 0);
        _calGrid.Controls.Add(_lblWeekday6, 6, 0);
        _calGrid.Controls.Add(_calDay0, 0, 1);
        _calGrid.Controls.Add(_calDay1, 1, 1);
        _calGrid.Controls.Add(_calDay2, 2, 1);
        _calGrid.Controls.Add(_calDay3, 3, 1);
        _calGrid.Controls.Add(_calDay4, 4, 1);
        _calGrid.Controls.Add(_calDay5, 5, 1);
        _calGrid.Controls.Add(_calDay6, 6, 1);
        _calGrid.Controls.Add(_calDay7, 0, 2);
        _calGrid.Controls.Add(_calDay8, 1, 2);
        _calGrid.Controls.Add(_calDay9, 2, 2);
        _calGrid.Controls.Add(_calDay10, 3, 2);
        _calGrid.Controls.Add(_calDay11, 4, 2);
        _calGrid.Controls.Add(_calDay12, 5, 2);
        _calGrid.Controls.Add(_calDay13, 6, 2);
        _calGrid.Controls.Add(_calDay14, 0, 3);
        _calGrid.Controls.Add(_calDay15, 1, 3);
        _calGrid.Controls.Add(_calDay16, 2, 3);
        _calGrid.Controls.Add(_calDay17, 3, 3);
        _calGrid.Controls.Add(_calDay18, 4, 3);
        _calGrid.Controls.Add(_calDay19, 5, 3);
        _calGrid.Controls.Add(_calDay20, 6, 3);
        _calGrid.Controls.Add(_calDay21, 0, 4);
        _calGrid.Controls.Add(_calDay22, 1, 4);
        _calGrid.Controls.Add(_calDay23, 2, 4);
        _calGrid.Controls.Add(_calDay24, 3, 4);
        _calGrid.Controls.Add(_calDay25, 4, 4);
        _calGrid.Controls.Add(_calDay26, 5, 4);
        _calGrid.Controls.Add(_calDay27, 6, 4);
        _calGrid.Controls.Add(_calDay28, 0, 5);
        _calGrid.Controls.Add(_calDay29, 1, 5);
        _calGrid.Controls.Add(_calDay30, 2, 5);
        _calGrid.Controls.Add(_calDay31, 3, 5);
        _calGrid.Controls.Add(_calDay32, 4, 5);
        _calGrid.Controls.Add(_calDay33, 5, 5);
        _calGrid.Controls.Add(_calDay34, 6, 5);
        _calGrid.Controls.Add(_calDay35, 0, 6);
        _calGrid.Controls.Add(_calDay36, 1, 6);
        _calGrid.Controls.Add(_calDay37, 2, 6);
        _calGrid.Controls.Add(_calDay38, 3, 6);
        _calGrid.Controls.Add(_calDay39, 4, 6);
        _calGrid.Controls.Add(_calDay40, 5, 6);
        _calGrid.Controls.Add(_calDay41, 6, 6);
        _calGrid.Dock = DockStyle.Fill;
        _calGrid.Location = new Point(0, 30);
        _calGrid.Margin = new Padding(3);
        _calGrid.Name = "_calGrid";
        _calGrid.RowCount = 7;
        _calGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 14.2857141F));
        _calGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 14.2857141F));
        _calGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 14.2857141F));
        _calGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 14.2857141F));
        _calGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 14.2857141F));
        _calGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 14.2857141F));
        _calGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 14.2857141F));
        _calGrid.Size = new Size(267, 218);
        _calGrid.TabIndex = 1;
        // 
        // _lblWeekday0
        // 
        _lblWeekday0.Dock = DockStyle.Fill;
        _lblWeekday0.Location = new Point(3, 0);
        _lblWeekday0.Name = "_lblWeekday0";
        _lblWeekday0.Size = new Size(31, 31);
        _lblWeekday0.TabIndex = 0;
        resources.ApplyResources(_lblWeekday0, "_lblWeekday0");
        _lblWeekday0.TextAlign = ContentAlignment.MiddleCenter;
        // 
        // _lblWeekday1
        // 
        _lblWeekday1.Dock = DockStyle.Fill;
        _lblWeekday1.Location = new Point(41, 0);
        _lblWeekday1.Name = "_lblWeekday1";
        _lblWeekday1.Size = new Size(31, 31);
        _lblWeekday1.TabIndex = 1;
        resources.ApplyResources(_lblWeekday1, "_lblWeekday1");
        _lblWeekday1.TextAlign = ContentAlignment.MiddleCenter;
        // 
        // _lblWeekday2
        // 
        _lblWeekday2.Dock = DockStyle.Fill;
        _lblWeekday2.Location = new Point(78, 0);
        _lblWeekday2.Name = "_lblWeekday2";
        _lblWeekday2.Size = new Size(31, 31);
        _lblWeekday2.TabIndex = 2;
        resources.ApplyResources(_lblWeekday2, "_lblWeekday2");
        _lblWeekday2.TextAlign = ContentAlignment.MiddleCenter;
        // 
        // _lblWeekday3
        // 
        _lblWeekday3.Dock = DockStyle.Fill;
        _lblWeekday3.Location = new Point(116, 0);
        _lblWeekday3.Name = "_lblWeekday3";
        _lblWeekday3.Size = new Size(31, 31);
        _lblWeekday3.TabIndex = 3;
        resources.ApplyResources(_lblWeekday3, "_lblWeekday3");
        _lblWeekday3.TextAlign = ContentAlignment.MiddleCenter;
        // 
        // _lblWeekday4
        // 
        _lblWeekday4.Dock = DockStyle.Fill;
        _lblWeekday4.Location = new Point(154, 0);
        _lblWeekday4.Name = "_lblWeekday4";
        _lblWeekday4.Size = new Size(31, 31);
        _lblWeekday4.TabIndex = 4;
        resources.ApplyResources(_lblWeekday4, "_lblWeekday4");
        _lblWeekday4.TextAlign = ContentAlignment.MiddleCenter;
        // 
        // _lblWeekday5
        // 
        _lblWeekday5.Dock = DockStyle.Fill;
        _lblWeekday5.Location = new Point(191, 0);
        _lblWeekday5.Name = "_lblWeekday5";
        _lblWeekday5.Size = new Size(31, 31);
        _lblWeekday5.TabIndex = 5;
        resources.ApplyResources(_lblWeekday5, "_lblWeekday5");
        _lblWeekday5.TextAlign = ContentAlignment.MiddleCenter;
        // 
        // _lblWeekday6
        // 
        _lblWeekday6.Dock = DockStyle.Fill;
        _lblWeekday6.Location = new Point(229, 0);
        _lblWeekday6.Name = "_lblWeekday6";
        _lblWeekday6.Size = new Size(35, 31);
        _lblWeekday6.TabIndex = 6;
        resources.ApplyResources(_lblWeekday6, "_lblWeekday6");
        _lblWeekday6.TextAlign = ContentAlignment.MiddleCenter;
        // 
        // _calDay0
        // 
        _calDay0.Dock = DockStyle.Fill;
        _calDay0.FlatStyle = FlatStyle.Flat;
        _calDay0.Location = new Point(1, 32);
        _calDay0.Margin = new Padding(1);
        _calDay0.Name = "_calDay0";
        _calDay0.Size = new Size(36, 30);
        _calDay0.TabIndex = 7;
        _calDay0.UseVisualStyleBackColor = true;
        // 
        // _calDay1
        // 
        _calDay1.Dock = DockStyle.Fill;
        _calDay1.FlatStyle = FlatStyle.Flat;
        _calDay1.Location = new Point(38, 32);
        _calDay1.Margin = new Padding(1);
        _calDay1.Name = "_calDay1";
        _calDay1.Size = new Size(36, 30);
        _calDay1.TabIndex = 8;
        _calDay1.UseVisualStyleBackColor = true;
        // 
        // _calDay2
        // 
        _calDay2.Dock = DockStyle.Fill;
        _calDay2.FlatStyle = FlatStyle.Flat;
        _calDay2.Location = new Point(76, 32);
        _calDay2.Margin = new Padding(1);
        _calDay2.Name = "_calDay2";
        _calDay2.Size = new Size(36, 30);
        _calDay2.TabIndex = 9;
        _calDay2.UseVisualStyleBackColor = true;
        // 
        // _calDay3
        // 
        _calDay3.Dock = DockStyle.Fill;
        _calDay3.FlatStyle = FlatStyle.Flat;
        _calDay3.Location = new Point(114, 32);
        _calDay3.Margin = new Padding(1);
        _calDay3.Name = "_calDay3";
        _calDay3.Size = new Size(36, 30);
        _calDay3.TabIndex = 10;
        _calDay3.UseVisualStyleBackColor = true;
        // 
        // _calDay4
        // 
        _calDay4.Dock = DockStyle.Fill;
        _calDay4.FlatStyle = FlatStyle.Flat;
        _calDay4.Location = new Point(151, 32);
        _calDay4.Margin = new Padding(1);
        _calDay4.Name = "_calDay4";
        _calDay4.Size = new Size(36, 30);
        _calDay4.TabIndex = 11;
        _calDay4.UseVisualStyleBackColor = true;
        // 
        // _calDay5
        // 
        _calDay5.Dock = DockStyle.Fill;
        _calDay5.FlatStyle = FlatStyle.Flat;
        _calDay5.Location = new Point(189, 32);
        _calDay5.Margin = new Padding(1);
        _calDay5.Name = "_calDay5";
        _calDay5.Size = new Size(36, 30);
        _calDay5.TabIndex = 12;
        _calDay5.UseVisualStyleBackColor = true;
        // 
        // _calDay6
        // 
        _calDay6.Dock = DockStyle.Fill;
        _calDay6.FlatStyle = FlatStyle.Flat;
        _calDay6.Location = new Point(226, 32);
        _calDay6.Margin = new Padding(1);
        _calDay6.Name = "_calDay6";
        _calDay6.Size = new Size(40, 30);
        _calDay6.TabIndex = 13;
        _calDay6.UseVisualStyleBackColor = true;
        // 
        // _calDay7
        // 
        _calDay7.Dock = DockStyle.Fill;
        _calDay7.FlatStyle = FlatStyle.Flat;
        _calDay7.Location = new Point(1, 63);
        _calDay7.Margin = new Padding(1);
        _calDay7.Name = "_calDay7";
        _calDay7.Size = new Size(36, 30);
        _calDay7.TabIndex = 14;
        _calDay7.UseVisualStyleBackColor = true;
        // 
        // _calDay8
        // 
        _calDay8.Dock = DockStyle.Fill;
        _calDay8.FlatStyle = FlatStyle.Flat;
        _calDay8.Location = new Point(38, 63);
        _calDay8.Margin = new Padding(1);
        _calDay8.Name = "_calDay8";
        _calDay8.Size = new Size(36, 30);
        _calDay8.TabIndex = 15;
        _calDay8.UseVisualStyleBackColor = true;
        // 
        // _calDay9
        // 
        _calDay9.Dock = DockStyle.Fill;
        _calDay9.FlatStyle = FlatStyle.Flat;
        _calDay9.Location = new Point(76, 63);
        _calDay9.Margin = new Padding(1);
        _calDay9.Name = "_calDay9";
        _calDay9.Size = new Size(36, 30);
        _calDay9.TabIndex = 16;
        _calDay9.UseVisualStyleBackColor = true;
        // 
        // _calDay10
        // 
        _calDay10.Dock = DockStyle.Fill;
        _calDay10.FlatStyle = FlatStyle.Flat;
        _calDay10.Location = new Point(114, 63);
        _calDay10.Margin = new Padding(1);
        _calDay10.Name = "_calDay10";
        _calDay10.Size = new Size(36, 30);
        _calDay10.TabIndex = 17;
        _calDay10.UseVisualStyleBackColor = true;
        // 
        // _calDay11
        // 
        _calDay11.Dock = DockStyle.Fill;
        _calDay11.FlatStyle = FlatStyle.Flat;
        _calDay11.Location = new Point(151, 63);
        _calDay11.Margin = new Padding(1);
        _calDay11.Name = "_calDay11";
        _calDay11.Size = new Size(36, 30);
        _calDay11.TabIndex = 18;
        _calDay11.UseVisualStyleBackColor = true;
        // 
        // _calDay12
        // 
        _calDay12.Dock = DockStyle.Fill;
        _calDay12.FlatStyle = FlatStyle.Flat;
        _calDay12.Location = new Point(189, 63);
        _calDay12.Margin = new Padding(1);
        _calDay12.Name = "_calDay12";
        _calDay12.Size = new Size(36, 30);
        _calDay12.TabIndex = 19;
        _calDay12.UseVisualStyleBackColor = true;
        // 
        // _calDay13
        // 
        _calDay13.Dock = DockStyle.Fill;
        _calDay13.FlatStyle = FlatStyle.Flat;
        _calDay13.Location = new Point(226, 63);
        _calDay13.Margin = new Padding(1);
        _calDay13.Name = "_calDay13";
        _calDay13.Size = new Size(40, 30);
        _calDay13.TabIndex = 20;
        _calDay13.UseVisualStyleBackColor = true;
        // 
        // _calDay14
        // 
        _calDay14.Dock = DockStyle.Fill;
        _calDay14.FlatStyle = FlatStyle.Flat;
        _calDay14.Location = new Point(1, 94);
        _calDay14.Margin = new Padding(1);
        _calDay14.Name = "_calDay14";
        _calDay14.Size = new Size(36, 30);
        _calDay14.TabIndex = 21;
        _calDay14.UseVisualStyleBackColor = true;
        // 
        // _calDay15
        // 
        _calDay15.Dock = DockStyle.Fill;
        _calDay15.FlatStyle = FlatStyle.Flat;
        _calDay15.Location = new Point(38, 94);
        _calDay15.Margin = new Padding(1);
        _calDay15.Name = "_calDay15";
        _calDay15.Size = new Size(36, 30);
        _calDay15.TabIndex = 22;
        _calDay15.UseVisualStyleBackColor = true;
        // 
        // _calDay16
        // 
        _calDay16.Dock = DockStyle.Fill;
        _calDay16.FlatStyle = FlatStyle.Flat;
        _calDay16.Location = new Point(76, 94);
        _calDay16.Margin = new Padding(1);
        _calDay16.Name = "_calDay16";
        _calDay16.Size = new Size(36, 30);
        _calDay16.TabIndex = 23;
        _calDay16.UseVisualStyleBackColor = true;
        // 
        // _calDay17
        // 
        _calDay17.Dock = DockStyle.Fill;
        _calDay17.FlatStyle = FlatStyle.Flat;
        _calDay17.Location = new Point(114, 94);
        _calDay17.Margin = new Padding(1);
        _calDay17.Name = "_calDay17";
        _calDay17.Size = new Size(36, 30);
        _calDay17.TabIndex = 24;
        _calDay17.UseVisualStyleBackColor = true;
        // 
        // _calDay18
        // 
        _calDay18.Dock = DockStyle.Fill;
        _calDay18.FlatStyle = FlatStyle.Flat;
        _calDay18.Location = new Point(151, 94);
        _calDay18.Margin = new Padding(1);
        _calDay18.Name = "_calDay18";
        _calDay18.Size = new Size(36, 30);
        _calDay18.TabIndex = 25;
        _calDay18.UseVisualStyleBackColor = true;
        // 
        // _calDay19
        // 
        _calDay19.Dock = DockStyle.Fill;
        _calDay19.FlatStyle = FlatStyle.Flat;
        _calDay19.Location = new Point(189, 94);
        _calDay19.Margin = new Padding(1);
        _calDay19.Name = "_calDay19";
        _calDay19.Size = new Size(36, 30);
        _calDay19.TabIndex = 26;
        _calDay19.UseVisualStyleBackColor = true;
        // 
        // _calDay20
        // 
        _calDay20.Dock = DockStyle.Fill;
        _calDay20.FlatStyle = FlatStyle.Flat;
        _calDay20.Location = new Point(226, 94);
        _calDay20.Margin = new Padding(1);
        _calDay20.Name = "_calDay20";
        _calDay20.Size = new Size(40, 30);
        _calDay20.TabIndex = 27;
        _calDay20.UseVisualStyleBackColor = true;
        // 
        // _calDay21
        // 
        _calDay21.Dock = DockStyle.Fill;
        _calDay21.FlatStyle = FlatStyle.Flat;
        _calDay21.Location = new Point(1, 126);
        _calDay21.Margin = new Padding(1);
        _calDay21.Name = "_calDay21";
        _calDay21.Size = new Size(36, 30);
        _calDay21.TabIndex = 28;
        _calDay21.UseVisualStyleBackColor = true;
        // 
        // _calDay22
        // 
        _calDay22.Dock = DockStyle.Fill;
        _calDay22.FlatStyle = FlatStyle.Flat;
        _calDay22.Location = new Point(38, 126);
        _calDay22.Margin = new Padding(1);
        _calDay22.Name = "_calDay22";
        _calDay22.Size = new Size(36, 30);
        _calDay22.TabIndex = 29;
        _calDay22.UseVisualStyleBackColor = true;
        // 
        // _calDay23
        // 
        _calDay23.Dock = DockStyle.Fill;
        _calDay23.FlatStyle = FlatStyle.Flat;
        _calDay23.Location = new Point(76, 126);
        _calDay23.Margin = new Padding(1);
        _calDay23.Name = "_calDay23";
        _calDay23.Size = new Size(36, 30);
        _calDay23.TabIndex = 30;
        _calDay23.UseVisualStyleBackColor = true;
        // 
        // _calDay24
        // 
        _calDay24.Dock = DockStyle.Fill;
        _calDay24.FlatStyle = FlatStyle.Flat;
        _calDay24.Location = new Point(114, 126);
        _calDay24.Margin = new Padding(1);
        _calDay24.Name = "_calDay24";
        _calDay24.Size = new Size(36, 30);
        _calDay24.TabIndex = 31;
        _calDay24.UseVisualStyleBackColor = true;
        // 
        // _calDay25
        // 
        _calDay25.Dock = DockStyle.Fill;
        _calDay25.FlatStyle = FlatStyle.Flat;
        _calDay25.Location = new Point(151, 126);
        _calDay25.Margin = new Padding(1);
        _calDay25.Name = "_calDay25";
        _calDay25.Size = new Size(36, 30);
        _calDay25.TabIndex = 32;
        _calDay25.UseVisualStyleBackColor = true;
        // 
        // _calDay26
        // 
        _calDay26.Dock = DockStyle.Fill;
        _calDay26.FlatStyle = FlatStyle.Flat;
        _calDay26.Location = new Point(189, 126);
        _calDay26.Margin = new Padding(1);
        _calDay26.Name = "_calDay26";
        _calDay26.Size = new Size(36, 30);
        _calDay26.TabIndex = 33;
        _calDay26.UseVisualStyleBackColor = true;
        // 
        // _calDay27
        // 
        _calDay27.Dock = DockStyle.Fill;
        _calDay27.FlatStyle = FlatStyle.Flat;
        _calDay27.Location = new Point(226, 126);
        _calDay27.Margin = new Padding(1);
        _calDay27.Name = "_calDay27";
        _calDay27.Size = new Size(40, 30);
        _calDay27.TabIndex = 34;
        _calDay27.UseVisualStyleBackColor = true;
        // 
        // _calDay28
        // 
        _calDay28.Dock = DockStyle.Fill;
        _calDay28.FlatStyle = FlatStyle.Flat;
        _calDay28.Location = new Point(1, 157);
        _calDay28.Margin = new Padding(1);
        _calDay28.Name = "_calDay28";
        _calDay28.Size = new Size(36, 30);
        _calDay28.TabIndex = 35;
        _calDay28.UseVisualStyleBackColor = true;
        // 
        // _calDay29
        // 
        _calDay29.Dock = DockStyle.Fill;
        _calDay29.FlatStyle = FlatStyle.Flat;
        _calDay29.Location = new Point(38, 157);
        _calDay29.Margin = new Padding(1);
        _calDay29.Name = "_calDay29";
        _calDay29.Size = new Size(36, 30);
        _calDay29.TabIndex = 36;
        _calDay29.UseVisualStyleBackColor = true;
        // 
        // _calDay30
        // 
        _calDay30.Dock = DockStyle.Fill;
        _calDay30.FlatStyle = FlatStyle.Flat;
        _calDay30.Location = new Point(76, 157);
        _calDay30.Margin = new Padding(1);
        _calDay30.Name = "_calDay30";
        _calDay30.Size = new Size(36, 30);
        _calDay30.TabIndex = 37;
        _calDay30.UseVisualStyleBackColor = true;
        // 
        // _calDay31
        // 
        _calDay31.Dock = DockStyle.Fill;
        _calDay31.FlatStyle = FlatStyle.Flat;
        _calDay31.Location = new Point(114, 157);
        _calDay31.Margin = new Padding(1);
        _calDay31.Name = "_calDay31";
        _calDay31.Size = new Size(36, 30);
        _calDay31.TabIndex = 38;
        _calDay31.UseVisualStyleBackColor = true;
        // 
        // _calDay32
        // 
        _calDay32.Dock = DockStyle.Fill;
        _calDay32.FlatStyle = FlatStyle.Flat;
        _calDay32.Location = new Point(151, 157);
        _calDay32.Margin = new Padding(1);
        _calDay32.Name = "_calDay32";
        _calDay32.Size = new Size(36, 30);
        _calDay32.TabIndex = 39;
        _calDay32.UseVisualStyleBackColor = true;
        // 
        // _calDay33
        // 
        _calDay33.Dock = DockStyle.Fill;
        _calDay33.FlatStyle = FlatStyle.Flat;
        _calDay33.Location = new Point(189, 157);
        _calDay33.Margin = new Padding(1);
        _calDay33.Name = "_calDay33";
        _calDay33.Size = new Size(36, 30);
        _calDay33.TabIndex = 40;
        _calDay33.UseVisualStyleBackColor = true;
        // 
        // _calDay34
        // 
        _calDay34.Dock = DockStyle.Fill;
        _calDay34.FlatStyle = FlatStyle.Flat;
        _calDay34.Location = new Point(226, 157);
        _calDay34.Margin = new Padding(1);
        _calDay34.Name = "_calDay34";
        _calDay34.Size = new Size(40, 30);
        _calDay34.TabIndex = 41;
        _calDay34.UseVisualStyleBackColor = true;
        // 
        // _calDay35
        // 
        _calDay35.Dock = DockStyle.Fill;
        _calDay35.FlatStyle = FlatStyle.Flat;
        _calDay35.Location = new Point(1, 188);
        _calDay35.Margin = new Padding(1);
        _calDay35.Name = "_calDay35";
        _calDay35.Size = new Size(36, 30);
        _calDay35.TabIndex = 42;
        _calDay35.UseVisualStyleBackColor = true;
        // 
        // _calDay36
        // 
        _calDay36.Dock = DockStyle.Fill;
        _calDay36.FlatStyle = FlatStyle.Flat;
        _calDay36.Location = new Point(38, 188);
        _calDay36.Margin = new Padding(1);
        _calDay36.Name = "_calDay36";
        _calDay36.Size = new Size(36, 30);
        _calDay36.TabIndex = 43;
        _calDay36.UseVisualStyleBackColor = true;
        // 
        // _calDay37
        // 
        _calDay37.Dock = DockStyle.Fill;
        _calDay37.FlatStyle = FlatStyle.Flat;
        _calDay37.Location = new Point(76, 188);
        _calDay37.Margin = new Padding(1);
        _calDay37.Name = "_calDay37";
        _calDay37.Size = new Size(36, 30);
        _calDay37.TabIndex = 44;
        _calDay37.UseVisualStyleBackColor = true;
        // 
        // _calDay38
        // 
        _calDay38.Dock = DockStyle.Fill;
        _calDay38.FlatStyle = FlatStyle.Flat;
        _calDay38.Location = new Point(114, 188);
        _calDay38.Margin = new Padding(1);
        _calDay38.Name = "_calDay38";
        _calDay38.Size = new Size(36, 30);
        _calDay38.TabIndex = 45;
        _calDay38.UseVisualStyleBackColor = true;
        // 
        // _calDay39
        // 
        _calDay39.Dock = DockStyle.Fill;
        _calDay39.FlatStyle = FlatStyle.Flat;
        _calDay39.Location = new Point(151, 188);
        _calDay39.Margin = new Padding(1);
        _calDay39.Name = "_calDay39";
        _calDay39.Size = new Size(36, 30);
        _calDay39.TabIndex = 46;
        _calDay39.UseVisualStyleBackColor = true;
        // 
        // _calDay40
        // 
        _calDay40.Dock = DockStyle.Fill;
        _calDay40.FlatStyle = FlatStyle.Flat;
        _calDay40.Location = new Point(189, 188);
        _calDay40.Margin = new Padding(1);
        _calDay40.Name = "_calDay40";
        _calDay40.Size = new Size(36, 30);
        _calDay40.TabIndex = 47;
        _calDay40.UseVisualStyleBackColor = true;
        // 
        // _calDay41
        // 
        _calDay41.Dock = DockStyle.Fill;
        _calDay41.FlatStyle = FlatStyle.Flat;
        _calDay41.Location = new Point(226, 188);
        _calDay41.Margin = new Padding(1);
        _calDay41.Name = "_calDay41";
        _calDay41.Size = new Size(40, 30);
        _calDay41.TabIndex = 48;
        _calDay41.UseVisualStyleBackColor = true;
        // 
        // _calNav
        // 
        _calNav.ColumnCount = 3;
        _calNav.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 52F));
        _calNav.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _calNav.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 52F));
        _calNav.Controls.Add(_btnPrevMonth, 0, 0);
        _calNav.Controls.Add(_lblMonth, 1, 0);
        _calNav.Controls.Add(_btnNextMonth, 2, 0);
        _calNav.Dock = DockStyle.Top;
        _calNav.Location = new Point(0, 0);
        _calNav.Margin = new Padding(3);
        _calNav.Name = "_calNav";
        _calNav.RowCount = 1;
        _calNav.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _calNav.Size = new Size(267, 30);
        _calNav.TabIndex = 0;
        // 
        // _btnPrevMonth
        // 
        _btnPrevMonth.Dock = DockStyle.Fill;
        _btnPrevMonth.Enabled = false;
        _btnPrevMonth.Location = new Point(3, 3);
        _btnPrevMonth.Margin = new Padding(3);
        _btnPrevMonth.Name = "_btnPrevMonth";
        _btnPrevMonth.Size = new Size(46, 24);
        _btnPrevMonth.TabIndex = 0;
        _btnPrevMonth.Text = "◀";
        _btnPrevMonth.UseVisualStyleBackColor = true;
        // 
        // _lblMonth
        // 
        _lblMonth.Dock = DockStyle.Fill;
        _lblMonth.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _lblMonth.Location = new Point(55, 0);
        _lblMonth.Margin = new Padding(3, 0, 3, 0);
        _lblMonth.Name = "_lblMonth";
        _lblMonth.Size = new Size(157, 30);
        _lblMonth.TabIndex = 1;
        _lblMonth.TextAlign = ContentAlignment.MiddleCenter;
        // 
        // _btnNextMonth
        // 
        _btnNextMonth.Dock = DockStyle.Fill;
        _btnNextMonth.Enabled = false;
        _btnNextMonth.Location = new Point(218, 3);
        _btnNextMonth.Margin = new Padding(3);
        _btnNextMonth.Name = "_btnNextMonth";
        _btnNextMonth.Size = new Size(46, 24);
        _btnNextMonth.TabIndex = 2;
        _btnNextMonth.Text = "▶";
        _btnNextMonth.UseVisualStyleBackColor = true;
        // 
        // _hoursPanel
        // 
        resources.ApplyResources(_hoursPanel, "_hoursPanel");
        _hoursPanel.AutoScroll = true;
        _hoursPanel.Dock = DockStyle.Fill;
        _hoursPanel.Location = new Point(11, 266);
        _hoursPanel.Margin = new Padding(3);
        _hoursPanel.Name = "_hoursPanel";
        _hoursPanel.Size = new Size(267, 123);
        _hoursPanel.TabIndex = 1;
        // 
        // _eventsPanel
        // 
        _eventsPanel.Controls.Add(_eventsList);
        _eventsPanel.Controls.Add(_lblEventsTitle);
        _eventsPanel.Dock = DockStyle.Fill;
        _eventsPanel.Location = new Point(8, 397);
        _eventsPanel.Margin = new Padding(0, 4, 0, 0);
        _eventsPanel.Name = "_eventsPanel";
        _eventsPanel.Size = new Size(274, 102);
        _eventsPanel.TabIndex = 2;
        // 
        // _eventsList
        // 
        _eventsList.Dock = DockStyle.Fill;
        _eventsList.Enabled = false;
        _eventsList.FormattingEnabled = true;
        _eventsList.IntegralHeight = false;
        _eventsList.Location = new Point(0, 17);
        _eventsList.Margin = new Padding(3);
        _eventsList.Name = "_eventsList";
        _eventsList.Size = new Size(274, 86);
        _eventsList.TabIndex = 0;
        // 
        // _lblEventsTitle
        // 
        _lblEventsTitle.AutoSize = true;
        _lblEventsTitle.Dock = DockStyle.Top;
        _lblEventsTitle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _lblEventsTitle.Location = new Point(0, 0);
        _lblEventsTitle.Margin = new Padding(0, 6, 0, 4);
        _lblEventsTitle.Name = "_lblEventsTitle";
        _lblEventsTitle.Size = new Size(109, 17);
        _lblEventsTitle.TabIndex = 1;
        resources.ApplyResources(_lblEventsTitle, "_lblEventsTitle");
        // 
        // _grid
        // 
        resources.ApplyResources(_grid, "_grid");
        _grid.ColumnCount = 2;
        _grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        _grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        _grid.Dock = DockStyle.Fill;
        _grid.Location = new Point(290, 165);
        _grid.Margin = new Padding(3);
        _grid.Name = "_grid";
        _grid.RowCount = 2;
        _grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        _grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        _grid.Size = new Size(994, 507);
        _grid.TabIndex = 3;
        // 
        // _lblStatus
        // 
        _lblStatus.Dock = DockStyle.Bottom;
        _lblStatus.Location = new Point(0, 672);
        _lblStatus.Margin = new Padding(3, 0, 3, 0);
        _lblStatus.Name = "_lblStatus";
        _lblStatus.Size = new Size(1283, 28);
        _lblStatus.TabIndex = 4;
        resources.ApplyResources(_lblStatus, "_lblStatus");
        _lblStatus.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _recentMenu
        // 
        _recentMenu.ImageScalingSize = new Size(16, 16);
        _recentMenu.Name = "_recentMenu";
        _recentMenu.Size = new Size(49, 3);
        // 
        // _clockTimer
        // 
        _clockTimer.Interval = 400;
        // 
        // MainForm
        // 
        AllowDrop = true;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1342, 863);
        Controls.Add(_grid);
        Controls.Add(_leftPanel);
        Controls.Add(_playbackBar);
        Controls.Add(_topBar);
        Controls.Add(_lblStatus);
        KeyPreview = true;
        Margin = new Padding(3);
        MinimumSize = new Size(960, 620);
        Name = "MainForm";
        resources.ApplyResources(this, "$this");
        _pairTheme.ResumeLayout(false);
        _pairTheme.PerformLayout();
        _pairLanguage.ResumeLayout(false);
        _pairLanguage.PerformLayout();
        _topBar.ResumeLayout(false);
        _topBar.PerformLayout();
        _pairRate.ResumeLayout(false);
        _pairRate.PerformLayout();
        _pairAudio.ResumeLayout(false);
        _pairAudio.PerformLayout();
        _pairQuality.ResumeLayout(false);
        _pairQuality.PerformLayout();
        _playbackBar.ResumeLayout(false);
        _playbackBar.PerformLayout();
        _seekGroup.ResumeLayout(false);
        _seekGroup.PerformLayout();
        ((ISupportInitialize)_seekBar).EndInit();
        _leftPanel.ResumeLayout(false);
        _calendarBox.ResumeLayout(false);
        _calGrid.ResumeLayout(false);
        _calNav.ResumeLayout(false);
        _eventsPanel.ResumeLayout(false);
        _eventsPanel.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private FlowLayoutPanel _topBar;
    private Button _btnOpenImg;
    private Button _btnOpenMp4Dir;
    private Button _btnWinDisk;
    private Button _btnSshDisk;
    private Button _btnDisconnect;
    private Button _btnRecent;
    private Label _lblSource;
    private Button _btnScanGap;
    private Button _btnCancelScan;
    private Button _btnSaveIndex;
    private Button _btnExport;
    private Button _btnExportQueue;
    private Button _btnStop;
    private Button _btnGrid;
    private Button _btnToggleSidebar;
    private Button _btnFfmpeg;
    private FlowLayoutPanel _pairTheme;
    private Label _lblTheme;
    private ComboBox _cmbTheme;
    private FlowLayoutPanel _pairLanguage;
    private Label _lblLanguage;
    private ComboBox _cmbLanguage;
    private FlowLayoutPanel _playbackBar;
    private Label _lblJumpCaption;
    private DateTimePicker _dtpJump;
    private Button _btnJump;
    private Button _btnPauseResume;
    private Button _btnRewind;
    private Button _btnFastForward;
    private FlowLayoutPanel _pairRate;
    private Label _lblRateCaption;
    private ComboBox _cmbRate;
    private FlowLayoutPanel _pairAudio;
    private Label _lblAudioCaption;
    private ComboBox _cmbAudio;
    private FlowLayoutPanel _pairQuality;
    private Label _lblQualityCaption;
    private ComboBox _cmbStreamPolicy;
    private CheckBox _chkSoloZoom;
    private FlowLayoutPanel _seekGroup;
    private Label _lblSeekCaption;
    private TrackBar _seekBar;
    private Label _lblClock;
    private TableLayoutPanel _leftPanel;
    private Panel _calendarBox;
    private TableLayoutPanel _calGrid;
    private TableLayoutPanel _calNav;
    private Button _btnPrevMonth;
    private Label _lblMonth;
    private Button _btnNextMonth;
    private FlowLayoutPanel _hoursPanel;
    private Panel _eventsPanel;
    private ListBox _eventsList;
    private Label _lblEventsTitle;
    private TableLayoutPanel _grid;
    private Label _lblStatus;
    private Label _lblWeekday0;
    private Label _lblWeekday1;
    private Label _lblWeekday2;
    private Label _lblWeekday3;
    private Label _lblWeekday4;
    private Label _lblWeekday5;
    private Label _lblWeekday6;
    private Button _calDay0;
    private Button _calDay1;
    private Button _calDay2;
    private Button _calDay3;
    private Button _calDay4;
    private Button _calDay5;
    private Button _calDay6;
    private Button _calDay7;
    private Button _calDay8;
    private Button _calDay9;
    private Button _calDay10;
    private Button _calDay11;
    private Button _calDay12;
    private Button _calDay13;
    private Button _calDay14;
    private Button _calDay15;
    private Button _calDay16;
    private Button _calDay17;
    private Button _calDay18;
    private Button _calDay19;
    private Button _calDay20;
    private Button _calDay21;
    private Button _calDay22;
    private Button _calDay23;
    private Button _calDay24;
    private Button _calDay25;
    private Button _calDay26;
    private Button _calDay27;
    private Button _calDay28;
    private Button _calDay29;
    private Button _calDay30;
    private Button _calDay31;
    private Button _calDay32;
    private Button _calDay33;
    private Button _calDay34;
    private Button _calDay35;
    private Button _calDay36;
    private Button _calDay37;
    private Button _calDay38;
    private Button _calDay39;
    private Button _calDay40;
    private Button _calDay41;
    private ContextMenuStrip _recentMenu;
    private System.Windows.Forms.Timer _clockTimer;
}
