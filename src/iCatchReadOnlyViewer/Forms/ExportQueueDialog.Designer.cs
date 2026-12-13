#nullable disable
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace iCatchReadOnlyViewer;

partial class ExportQueueDialog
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
        var resources = new System.ComponentModel.ComponentResourceManager(typeof(ExportQueueDialog));
        _listView = new ListView();
        _colRange = new ColumnHeader();
        _colStatus = new ColumnHeader();
        _colDetail = new ColumnHeader();
        _colOutputDir = new ColumnHeader();
        _topPanel = new TableLayoutPanel();
        _rangeRow = new FlowLayoutPanel();
        _lblFrom = new Label();
        _dtpFrom = new DateTimePicker();
        _lblTo = new Label();
        _dtpTo = new DateTimePicker();
        _btnAddRange = new Button();
        _btnAddCurrent = new Button();
        _btnAddAllDetected = new Button();
        _btnAddUnindexedOnly = new Button();
        _dirRow = new TableLayoutPanel();
        _lblOutputDir = new Label();
        _txtOutputDir = new TextBox();
        _btnBrowse = new Button();
        _btnApplyOutDir = new Button();
        _optRow = new FlowLayoutPanel();
        _chkFastCopy = new CheckBox();
        _chkNoAudio = new CheckBox();
        _chkIncludeLowFps = new CheckBox();
        _lblDiskLimit = new Label();
        _numDiskLimit = new NumericUpDown();
        _lblDiskInfo = new Label();
        _bottomPanel = new FlowLayoutPanel();
        _btnStart = new Button();
        _btnStop = new Button();
        _btnRemove = new Button();
        _btnRetryFailed = new Button();
        _btnClearDone = new Button();
        _btnClearAll = new Button();
        _btnSaveList = new Button();
        _btnLoadList = new Button();
        _lblSummary = new Label();
        _topPanel.SuspendLayout();
        _rangeRow.SuspendLayout();
        _dirRow.SuspendLayout();
        _optRow.SuspendLayout();
        ((ISupportInitialize)_numDiskLimit).BeginInit();
        _bottomPanel.SuspendLayout();
        SuspendLayout();
        // 
        // _listView
        // 
        resources.ApplyResources(_listView, "_listView");
        _listView.Columns.AddRange(new ColumnHeader[] { _colRange, _colStatus, _colDetail, _colOutputDir });
        _listView.Dock = DockStyle.Fill;
        _listView.FullRowSelect = true;
        _listView.GridLines = true;
        _listView.Location = new Point(0, 176);
        _listView.Margin = new Padding(3);
        _listView.Name = "_listView";
        _listView.Size = new Size(864, 292);
        _listView.TabIndex = 0;
        _listView.UseCompatibleStateImageBehavior = false;
        _listView.View = View.Details;
        // 
        // _colRange
        // 
        resources.ApplyResources(_colRange, "_colRange");
        _colRange.Width = 230;
        // 
        // _colStatus
        // 
        resources.ApplyResources(_colStatus, "_colStatus");
        _colStatus.Width = 105;
        // 
        // _colDetail
        // 
        resources.ApplyResources(_colDetail, "_colDetail");
        _colDetail.Width = 275;
        // 
        // _colOutputDir
        // 
        resources.ApplyResources(_colOutputDir, "_colOutputDir");
        _colOutputDir.Width = 220;
        // 
        // _topPanel
        // 
        _topPanel.AutoSize = true;
        _topPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _topPanel.ColumnCount = 1;
        _topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _topPanel.Controls.Add(_rangeRow, 0, 0);
        _topPanel.Controls.Add(_dirRow, 0, 1);
        _topPanel.Controls.Add(_optRow, 0, 2);
        _topPanel.Controls.Add(_lblDiskInfo, 0, 3);
        _topPanel.Dock = DockStyle.Top;
        _topPanel.Location = new Point(0, 0);
        _topPanel.Margin = new Padding(3);
        _topPanel.Name = "_topPanel";
        _topPanel.Padding = new Padding(10, 10, 10, 6);
        _topPanel.RowCount = 4;
        _topPanel.RowStyles.Add(new RowStyle());
        _topPanel.RowStyles.Add(new RowStyle());
        _topPanel.RowStyles.Add(new RowStyle());
        _topPanel.RowStyles.Add(new RowStyle());
        _topPanel.Size = new Size(864, 176);
        _topPanel.TabIndex = 1;
        // 
        // _rangeRow
        // 
        _rangeRow.AutoSize = true;
        _rangeRow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _rangeRow.Controls.Add(_lblFrom);
        _rangeRow.Controls.Add(_dtpFrom);
        _rangeRow.Controls.Add(_lblTo);
        _rangeRow.Controls.Add(_dtpTo);
        _rangeRow.Controls.Add(_btnAddRange);
        _rangeRow.Controls.Add(_btnAddCurrent);
        _rangeRow.Controls.Add(_btnAddAllDetected);
        _rangeRow.Controls.Add(_btnAddUnindexedOnly);
        _rangeRow.Controls.Add(_btnSaveList);
        _rangeRow.Controls.Add(_btnLoadList);
        _rangeRow.Dock = DockStyle.Fill;
        _rangeRow.Location = new Point(10, 10);
        _rangeRow.Margin = new Padding(0, 0, 0, 6);
        _rangeRow.Name = "_rangeRow";
        _rangeRow.Size = new Size(845, 70);
        _rangeRow.TabIndex = 0;
        // 
        // _lblFrom
        // 
        _lblFrom.AutoSize = true;
        _lblFrom.Location = new Point(0, 6);
        _lblFrom.Margin = new Padding(0, 6, 4, 0);
        _lblFrom.Name = "_lblFrom";
        _lblFrom.Size = new Size(22, 15);
        _lblFrom.TabIndex = 0;
        resources.ApplyResources(_lblFrom, "_lblFrom");
        // 
        // _dtpFrom
        // 
        resources.ApplyResources(_dtpFrom, "_dtpFrom");
        _dtpFrom.CustomFormat = "yyyy-MM-dd HH:mm:ss";
        _dtpFrom.Format = DateTimePickerFormat.Custom;
        _dtpFrom.Location = new Point(29, 3);
        _dtpFrom.Margin = new Padding(3);
        _dtpFrom.Name = "_dtpFrom";
        _dtpFrom.Size = new Size(175, 22);
        _dtpFrom.TabIndex = 1;
        // 
        // _lblTo
        // 
        _lblTo.AutoSize = true;
        _lblTo.Location = new Point(216, 6);
        _lblTo.Margin = new Padding(10, 6, 4, 0);
        _lblTo.Name = "_lblTo";
        _lblTo.Size = new Size(22, 15);
        _lblTo.TabIndex = 2;
        resources.ApplyResources(_lblTo, "_lblTo");
        // 
        // _dtpTo
        // 
        resources.ApplyResources(_dtpTo, "_dtpTo");
        _dtpTo.CustomFormat = "yyyy-MM-dd HH:mm:ss";
        _dtpTo.Format = DateTimePickerFormat.Custom;
        _dtpTo.Location = new Point(245, 3);
        _dtpTo.Margin = new Padding(3);
        _dtpTo.Name = "_dtpTo";
        _dtpTo.Size = new Size(175, 22);
        _dtpTo.TabIndex = 3;
        // 
        // _btnAddRange
        // 
        _btnAddRange.AutoSize = true;
        _btnAddRange.Location = new Point(426, 3);
        _btnAddRange.Margin = new Padding(3);
        _btnAddRange.Name = "_btnAddRange";
        _btnAddRange.Size = new Size(79, 29);
        _btnAddRange.TabIndex = 4;
        resources.ApplyResources(_btnAddRange, "_btnAddRange");
        _btnAddRange.UseVisualStyleBackColor = true;
        // 
        // _btnAddCurrent
        // 
        _btnAddCurrent.AutoSize = true;
        _btnAddCurrent.Location = new Point(511, 3);
        _btnAddCurrent.Margin = new Padding(3);
        _btnAddCurrent.Name = "_btnAddCurrent";
        _btnAddCurrent.Size = new Size(124, 29);
        _btnAddCurrent.TabIndex = 5;
        resources.ApplyResources(_btnAddCurrent, "_btnAddCurrent");
        _btnAddCurrent.UseVisualStyleBackColor = true;
        // 
        // _btnAddAllDetected
        // 
        _btnAddAllDetected.AutoSize = true;
        _btnAddAllDetected.Location = new Point(642, 3);
        _btnAddAllDetected.Margin = new Padding(3);
        _btnAddAllDetected.Name = "_btnAddAllDetected";
        _btnAddAllDetected.Size = new Size(139, 29);
        _btnAddAllDetected.TabIndex = 6;
        resources.ApplyResources(_btnAddAllDetected, "_btnAddAllDetected");
        _btnAddAllDetected.UseVisualStyleBackColor = true;
        // 
        // _btnAddUnindexedOnly
        // 
        _btnAddUnindexedOnly.AutoSize = true;
        _btnAddUnindexedOnly.Location = new Point(3, 38);
        _btnAddUnindexedOnly.Margin = new Padding(3);
        _btnAddUnindexedOnly.Name = "_btnAddUnindexedOnly";
        _btnAddUnindexedOnly.Size = new Size(160, 29);
        _btnAddUnindexedOnly.TabIndex = 7;
        resources.ApplyResources(_btnAddUnindexedOnly, "_btnAddUnindexedOnly");
        _btnAddUnindexedOnly.UseVisualStyleBackColor = true;
        // 
        // _dirRow
        // 
        _dirRow.AutoSize = true;
        _dirRow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _dirRow.ColumnCount = 4;
        _dirRow.ColumnStyles.Add(new ColumnStyle());
        _dirRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _dirRow.ColumnStyles.Add(new ColumnStyle());
        _dirRow.ColumnStyles.Add(new ColumnStyle());
        _dirRow.Controls.Add(_lblOutputDir, 0, 0);
        _dirRow.Controls.Add(_txtOutputDir, 1, 0);
        _dirRow.Controls.Add(_btnBrowse, 2, 0);
        _dirRow.Controls.Add(_btnApplyOutDir, 3, 0);
        _dirRow.Dock = DockStyle.Fill;
        _dirRow.Location = new Point(10, 86);
        _dirRow.Margin = new Padding(0, 0, 0, 4);
        _dirRow.Name = "_dirRow";
        _dirRow.RowCount = 1;
        _dirRow.RowStyles.Add(new RowStyle());
        _dirRow.Size = new Size(845, 35);
        _dirRow.TabIndex = 1;
        // 
        // _lblOutputDir
        // 
        _lblOutputDir.AutoSize = true;
        _lblOutputDir.Location = new Point(0, 6);
        _lblOutputDir.Margin = new Padding(0, 6, 6, 0);
        _lblOutputDir.Name = "_lblOutputDir";
        _lblOutputDir.Size = new Size(70, 15);
        _lblOutputDir.TabIndex = 0;
        resources.ApplyResources(_lblOutputDir, "_lblOutputDir");
        // 
        // _txtOutputDir
        // 
        resources.ApplyResources(_txtOutputDir, "_txtOutputDir");
        _txtOutputDir.Dock = DockStyle.Fill;
        _txtOutputDir.Location = new Point(79, 3);
        _txtOutputDir.Margin = new Padding(3);
        _txtOutputDir.Name = "_txtOutputDir";
        _txtOutputDir.Size = new Size(580, 22);
        _txtOutputDir.TabIndex = 1;
        // 
        // _btnBrowse
        // 
        _btnBrowse.AutoSize = true;
        _btnBrowse.Location = new Point(666, 3);
        _btnBrowse.Margin = new Padding(3);
        _btnBrowse.Name = "_btnBrowse";
        _btnBrowse.Size = new Size(75, 29);
        _btnBrowse.TabIndex = 2;
        resources.ApplyResources(_btnBrowse, "_btnBrowse");
        _btnBrowse.UseVisualStyleBackColor = true;
        // 
        // _btnApplyOutDir
        // 
        _btnApplyOutDir.AutoSize = true;
        _btnApplyOutDir.Enabled = false;
        _btnApplyOutDir.Location = new Point(747, 3);
        _btnApplyOutDir.Margin = new Padding(3);
        _btnApplyOutDir.Name = "_btnApplyOutDir";
        _btnApplyOutDir.Size = new Size(94, 29);
        _btnApplyOutDir.TabIndex = 3;
        resources.ApplyResources(_btnApplyOutDir, "_btnApplyOutDir");
        _btnApplyOutDir.UseVisualStyleBackColor = true;
        // 
        // _optRow
        // 
        _optRow.AutoSize = true;
        _optRow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _optRow.Controls.Add(_chkFastCopy);
        _optRow.Controls.Add(_chkNoAudio);
        _optRow.Controls.Add(_chkIncludeLowFps);
        _optRow.Controls.Add(_lblDiskLimit);
        _optRow.Controls.Add(_numDiskLimit);
        _optRow.Dock = DockStyle.Fill;
        _optRow.Location = new Point(10, 126);
        _optRow.Margin = new Padding(0);
        _optRow.Name = "_optRow";
        _optRow.Size = new Size(845, 23);
        _optRow.TabIndex = 2;
        // 
        // _chkFastCopy
        // 
        _chkFastCopy.AutoSize = true;
        _chkFastCopy.Location = new Point(0, 4);
        _chkFastCopy.Margin = new Padding(0, 4, 12, 0);
        _chkFastCopy.Name = "_chkFastCopy";
        _chkFastCopy.Size = new Size(133, 18);
        _chkFastCopy.TabIndex = 0;
        resources.ApplyResources(_chkFastCopy, "_chkFastCopy");
        _chkFastCopy.UseVisualStyleBackColor = true;
        // 
        // _chkNoAudio
        // 
        _chkNoAudio.AutoSize = true;
        _chkNoAudio.Location = new Point(145, 4);
        _chkNoAudio.Margin = new Padding(0, 4, 12, 0);
        _chkNoAudio.Name = "_chkNoAudio";
        _chkNoAudio.Size = new Size(135, 18);
        _chkNoAudio.TabIndex = 1;
        resources.ApplyResources(_chkNoAudio, "_chkNoAudio");
        _chkNoAudio.UseVisualStyleBackColor = true;
        // 
        // _chkIncludeLowFps
        // 
        _chkIncludeLowFps.AutoSize = true;
        _chkIncludeLowFps.Location = new Point(292, 4);
        _chkIncludeLowFps.Margin = new Padding(0, 4, 12, 0);
        _chkIncludeLowFps.Name = "_chkIncludeLowFps";
        _chkIncludeLowFps.Size = new Size(181, 18);
        _chkIncludeLowFps.TabIndex = 2;
        resources.ApplyResources(_chkIncludeLowFps, "_chkIncludeLowFps");
        _chkIncludeLowFps.UseVisualStyleBackColor = true;
        // 
        // _lblDiskLimit
        // 
        _lblDiskLimit.AutoSize = true;
        _lblDiskLimit.Location = new Point(485, 6);
        _lblDiskLimit.Margin = new Padding(0, 6, 0, 0);
        _lblDiskLimit.Name = "_lblDiskLimit";
        _lblDiskLimit.Size = new Size(103, 15);
        _lblDiskLimit.TabIndex = 3;
        resources.ApplyResources(_lblDiskLimit, "_lblDiskLimit");
        // 
        // _numDiskLimit
        // 
        resources.ApplyResources(_numDiskLimit, "_numDiskLimit");
        _numDiskLimit.Location = new Point(592, 2);
        _numDiskLimit.Margin = new Padding(4, 2, 0, 0);
        _numDiskLimit.Minimum = new decimal(new int[] { 10, 0, 0, 0 });
        _numDiskLimit.Name = "_numDiskLimit";
        _numDiskLimit.Size = new Size(64, 22);
        _numDiskLimit.TabIndex = 4;
        _numDiskLimit.Value = new decimal(new int[] { 10, 0, 0, 0 });
        // 
        // _lblDiskInfo
        // 
        _lblDiskInfo.AutoSize = true;
        _lblDiskInfo.Location = new Point(10, 153);
        _lblDiskInfo.Margin = new Padding(0, 4, 0, 2);
        _lblDiskInfo.Name = "_lblDiskInfo";
        _lblDiskInfo.Size = new Size(0, 15);
        _lblDiskInfo.TabIndex = 3;
        // 
        // _bottomPanel
        // 
        _bottomPanel.AutoSize = true;
        _bottomPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _bottomPanel.Controls.Add(_btnStart);
        _bottomPanel.Controls.Add(_btnStop);
        _bottomPanel.Controls.Add(_btnRemove);
        _bottomPanel.Controls.Add(_btnRetryFailed);
        _bottomPanel.Controls.Add(_btnClearDone);
        _bottomPanel.Controls.Add(_btnClearAll);
        _bottomPanel.Controls.Add(_lblSummary);
        _bottomPanel.Dock = DockStyle.Bottom;
        _bottomPanel.Location = new Point(0, 468);
        _bottomPanel.Margin = new Padding(3);
        _bottomPanel.Name = "_bottomPanel";
        _bottomPanel.Padding = new Padding(10, 8, 10, 10);
        _bottomPanel.Size = new Size(864, 53);
        _bottomPanel.TabIndex = 2;
        // 
        // _btnStart
        // 
        _btnStart.AutoSize = true;
        _btnStart.Location = new Point(13, 11);
        _btnStart.Margin = new Padding(3);
        _btnStart.Name = "_btnStart";
        _btnStart.Size = new Size(79, 29);
        _btnStart.TabIndex = 0;
        resources.ApplyResources(_btnStart, "_btnStart");
        _btnStart.UseVisualStyleBackColor = true;
        // 
        // _btnStop
        // 
        _btnStop.AutoSize = true;
        _btnStop.Enabled = false;
        _btnStop.Location = new Point(98, 11);
        _btnStop.Margin = new Padding(3);
        _btnStop.Name = "_btnStop";
        _btnStop.Size = new Size(79, 29);
        _btnStop.TabIndex = 1;
        resources.ApplyResources(_btnStop, "_btnStop");
        _btnStop.UseVisualStyleBackColor = true;
        // 
        // _btnRemove
        // 
        _btnRemove.AutoSize = true;
        _btnRemove.Location = new Point(184, 11);
        _btnRemove.Margin = new Padding(3);
        _btnRemove.Name = "_btnRemove";
        _btnRemove.Size = new Size(79, 29);
        _btnRemove.TabIndex = 2;
        resources.ApplyResources(_btnRemove, "_btnRemove");
        _btnRemove.UseVisualStyleBackColor = true;
        // 
        // _btnRetryFailed
        // 
        _btnRetryFailed.AutoSize = true;
        _btnRetryFailed.Enabled = false;
        _btnRetryFailed.Location = new Point(270, 11);
        _btnRetryFailed.Margin = new Padding(3);
        _btnRetryFailed.Name = "_btnRetryFailed";
        _btnRetryFailed.Size = new Size(130, 29);
        _btnRetryFailed.TabIndex = 3;
        resources.ApplyResources(_btnRetryFailed, "_btnRetryFailed");
        _btnRetryFailed.UseVisualStyleBackColor = true;
        // 
        // _btnClearDone
        // 
        _btnClearDone.AutoSize = true;
        _btnClearDone.Location = new Point(406, 11);
        _btnClearDone.Margin = new Padding(3);
        _btnClearDone.Name = "_btnClearDone";
        _btnClearDone.Size = new Size(94, 29);
        _btnClearDone.TabIndex = 4;
        resources.ApplyResources(_btnClearDone, "_btnClearDone");
        _btnClearDone.UseVisualStyleBackColor = true;
        // 
        // _btnClearAll
        // 
        _btnClearAll.AutoSize = true;
        _btnClearAll.Location = new Point(506, 11);
        _btnClearAll.Margin = new Padding(3);
        _btnClearAll.Name = "_btnClearAll";
        _btnClearAll.Size = new Size(79, 29);
        _btnClearAll.TabIndex = 5;
        resources.ApplyResources(_btnClearAll, "_btnClearAll");
        _btnClearAll.UseVisualStyleBackColor = true;
        // 
        // _btnSaveList
        // 
        _btnSaveList.AutoSize = true;
        _btnSaveList.Margin = new Padding(3);
        _btnSaveList.Name = "_btnSaveList";
        _btnSaveList.Size = new Size(88, 29);
        _btnSaveList.TabIndex = 6;
        resources.ApplyResources(_btnSaveList, "_btnSaveList");
        _btnSaveList.UseVisualStyleBackColor = true;
        // 
        // _btnLoadList
        // 
        _btnLoadList.AutoSize = true;
        _btnLoadList.Margin = new Padding(3);
        _btnLoadList.Name = "_btnLoadList";
        _btnLoadList.Size = new Size(88, 29);
        _btnLoadList.TabIndex = 7;
        resources.ApplyResources(_btnLoadList, "_btnLoadList");
        _btnLoadList.UseVisualStyleBackColor = true;
        // 
        // _lblSummary
        // 
        _lblSummary.AutoSize = true;
        _lblSummary.Location = new Point(601, 14);
        _lblSummary.Margin = new Padding(15, 8, 5, 0);
        _lblSummary.Name = "_lblSummary";
        _lblSummary.Size = new Size(62, 15);
        _lblSummary.TabIndex = 8;
        resources.ApplyResources(_lblSummary, "_lblSummary");
        // 
        // ExportQueueDialog
        // 
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(862, 513);
        Controls.Add(_listView);
        Controls.Add(_topPanel);
        Controls.Add(_bottomPanel);
        Margin = new Padding(3);
        MinimumSize = new Size(760, 480);
        Name = "ExportQueueDialog";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        resources.ApplyResources(this, "$this");
        _topPanel.ResumeLayout(false);
        _topPanel.PerformLayout();
        _rangeRow.ResumeLayout(false);
        _rangeRow.PerformLayout();
        _dirRow.ResumeLayout(false);
        _dirRow.PerformLayout();
        _optRow.ResumeLayout(false);
        _optRow.PerformLayout();
        ((ISupportInitialize)_numDiskLimit).EndInit();
        _bottomPanel.ResumeLayout(false);
        _bottomPanel.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private ListView _listView;
    private ColumnHeader _colRange;
    private ColumnHeader _colStatus;
    private ColumnHeader _colDetail;
    private ColumnHeader _colOutputDir;
    private TableLayoutPanel _topPanel;
    private FlowLayoutPanel _rangeRow;
    private Label _lblFrom;
    private DateTimePicker _dtpFrom;
    private Label _lblTo;
    private DateTimePicker _dtpTo;
    private Button _btnAddRange;
    private Button _btnAddCurrent;
    private Button _btnAddAllDetected;
    private Button _btnAddUnindexedOnly;
    private TableLayoutPanel _dirRow;
    private Label _lblOutputDir;
    private TextBox _txtOutputDir;
    private Button _btnBrowse;
    private Button _btnApplyOutDir;
    private FlowLayoutPanel _optRow;
    private CheckBox _chkFastCopy;
    private CheckBox _chkNoAudio;
    private CheckBox _chkIncludeLowFps;
    private Label _lblDiskLimit;
    private NumericUpDown _numDiskLimit;
    private Label _lblDiskInfo;
    private FlowLayoutPanel _bottomPanel;
    private Button _btnStart;
    private Button _btnStop;
    private Button _btnRemove;
    private Button _btnRetryFailed;
    private Button _btnClearDone;
    private Button _btnClearAll;
    private Button _btnSaveList;
    private Button _btnLoadList;
    private Label _lblSummary;
}
