#nullable disable
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace iCatchReadOnlyViewer;

partial class ExportOptionsDialog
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
        var resources = new System.ComponentModel.ComponentResourceManager(typeof(ExportOptionsDialog));
        _layout = new TableLayoutPanel();
        _rowTime = new FlowLayoutPanel();
        _lblStart = new Label();
        _txtStart = new TextBox();
        _lblEnd = new Label();
        _txtEnd = new TextBox();
        _rowPresets = new FlowLayoutPanel();
        _btn5m = new Button();
        _btnFull = new Button();
        _chkCopy = new CheckBox();
        _chkNoAudio = new CheckBox();
        _chkIncludeLowFps = new CheckBox();
        _rowDisk = new FlowLayoutPanel();
        _lblDiskLimit = new Label();
        _numDiskLimit = new NumericUpDown();
        _lblDiskHint = new Label();
        _rowButtons = new FlowLayoutPanel();
        _btnCancel = new Button();
        _btnOk = new Button();
        _layout.SuspendLayout();
        _rowTime.SuspendLayout();
        _rowPresets.SuspendLayout();
        _rowDisk.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_numDiskLimit).BeginInit();
        _rowButtons.SuspendLayout();
        SuspendLayout();
        //
        // _layout
        //
        _layout.AutoSize = true;
        _layout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _layout.ColumnCount = 1;
        _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _layout.Controls.Add(_rowTime, 0, 0);
        _layout.Controls.Add(_rowPresets, 0, 1);
        _layout.Controls.Add(_chkCopy, 0, 2);
        _layout.Controls.Add(_chkNoAudio, 0, 3);
        _layout.Controls.Add(_chkIncludeLowFps, 0, 4);
        _layout.Controls.Add(_rowDisk, 0, 5);
        _layout.Controls.Add(_lblDiskHint, 0, 6);
        _layout.Dock = DockStyle.Fill;
        _layout.Location = new Point(14, 14);
        _layout.Name = "_layout";
        _layout.RowCount = 7;
        _layout.RowStyles.Add(new RowStyle());
        _layout.RowStyles.Add(new RowStyle());
        _layout.RowStyles.Add(new RowStyle());
        _layout.RowStyles.Add(new RowStyle());
        _layout.RowStyles.Add(new RowStyle());
        _layout.RowStyles.Add(new RowStyle());
        _layout.RowStyles.Add(new RowStyle());
        _layout.TabIndex = 0;
        //
        // _rowTime
        //
        _rowTime.AutoSize = true;
        _rowTime.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _rowTime.Controls.Add(_lblStart);
        _rowTime.Controls.Add(_txtStart);
        _rowTime.Controls.Add(_lblEnd);
        _rowTime.Controls.Add(_txtEnd);
        _rowTime.Margin = new Padding(0, 0, 0, 4);
        _rowTime.Name = "_rowTime";
        _rowTime.TabIndex = 0;
        _rowTime.WrapContents = false;
        //
        // _lblStart
        //
        _lblStart.AutoSize = true;
        _lblStart.Margin = new Padding(0, 7, 2, 0);
        _lblStart.Name = "_lblStart";
        _lblStart.TabIndex = 0;
        resources.ApplyResources(_lblStart, "_lblStart");
        //
        // _txtStart
        //
        resources.ApplyResources(_txtStart, "_txtStart");
        _txtStart.Margin = new Padding(4, 4, 14, 4);
        _txtStart.Name = "_txtStart";
        _txtStart.Size = new Size(84, 23);
        _txtStart.TabIndex = 1;
        _txtStart.Text = "00:00";
        //
        // _lblEnd
        //
        _lblEnd.AutoSize = true;
        _lblEnd.Margin = new Padding(0, 7, 2, 0);
        _lblEnd.Name = "_lblEnd";
        _lblEnd.TabIndex = 2;
        resources.ApplyResources(_lblEnd, "_lblEnd");
        //
        // _txtEnd
        //
        resources.ApplyResources(_txtEnd, "_txtEnd");
        _txtEnd.Margin = new Padding(4, 4, 4, 4);
        _txtEnd.Name = "_txtEnd";
        _txtEnd.Size = new Size(84, 23);
        _txtEnd.TabIndex = 3;
        _txtEnd.Text = "59:59";
        //
        // _rowPresets
        //
        _rowPresets.AutoSize = true;
        _rowPresets.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _rowPresets.Controls.Add(_btn5m);
        _rowPresets.Controls.Add(_btnFull);
        _rowPresets.Margin = new Padding(0, 0, 0, 6);
        _rowPresets.Name = "_rowPresets";
        _rowPresets.TabIndex = 1;
        //
        // _btn5m
        //
        _btn5m.AutoSize = true;
        _btn5m.Margin = new Padding(0, 4, 8, 4);
        _btn5m.Name = "_btn5m";
        _btn5m.Padding = new Padding(8, 3, 8, 3);
        _btn5m.TabIndex = 0;
        resources.ApplyResources(_btn5m, "_btn5m");
        _btn5m.UseVisualStyleBackColor = true;
        //
        // _btnFull
        //
        _btnFull.AutoSize = true;
        _btnFull.Margin = new Padding(0, 4, 0, 4);
        _btnFull.Name = "_btnFull";
        _btnFull.Padding = new Padding(8, 3, 8, 3);
        _btnFull.TabIndex = 1;
        resources.ApplyResources(_btnFull, "_btnFull");
        _btnFull.UseVisualStyleBackColor = true;
        //
        // _chkCopy
        //
        _chkCopy.AutoSize = true;
        _chkCopy.Margin = new Padding(0, 4, 0, 2);
        _chkCopy.Name = "_chkCopy";
        _chkCopy.TabIndex = 2;
        resources.ApplyResources(_chkCopy, "_chkCopy");
        _chkCopy.UseVisualStyleBackColor = true;
        //
        // _chkNoAudio
        //
        _chkNoAudio.AutoSize = true;
        _chkNoAudio.Margin = new Padding(0, 2, 0, 2);
        _chkNoAudio.Name = "_chkNoAudio";
        _chkNoAudio.TabIndex = 3;
        resources.ApplyResources(_chkNoAudio, "_chkNoAudio");
        _chkNoAudio.UseVisualStyleBackColor = true;
        //
        // _chkIncludeLowFps
        //
        _chkIncludeLowFps.AutoSize = true;
        _chkIncludeLowFps.Margin = new Padding(0, 2, 0, 4);
        _chkIncludeLowFps.Name = "_chkIncludeLowFps";
        _chkIncludeLowFps.TabIndex = 4;
        resources.ApplyResources(_chkIncludeLowFps, "_chkIncludeLowFps");
        _chkIncludeLowFps.UseVisualStyleBackColor = true;
        //
        // _rowDisk
        //
        _rowDisk.AutoSize = true;
        _rowDisk.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _rowDisk.Controls.Add(_lblDiskLimit);
        _rowDisk.Controls.Add(_numDiskLimit);
        _rowDisk.Margin = new Padding(0, 4, 0, 2);
        _rowDisk.Name = "_rowDisk";
        _rowDisk.TabIndex = 5;
        _rowDisk.WrapContents = false;
        //
        // _lblDiskLimit
        //
        _lblDiskLimit.AutoSize = true;
        _lblDiskLimit.Margin = new Padding(0, 6, 6, 0);
        _lblDiskLimit.Name = "_lblDiskLimit";
        _lblDiskLimit.TabIndex = 0;
        resources.ApplyResources(_lblDiskLimit, "_lblDiskLimit");
        //
        // _numDiskLimit
        //
        resources.ApplyResources(_numDiskLimit, "_numDiskLimit");
        _numDiskLimit.Margin = new Padding(0, 2, 0, 2);
        _numDiskLimit.Minimum = new decimal(new int[] { 10, 0, 0, 0 });
        _numDiskLimit.Name = "_numDiskLimit";
        _numDiskLimit.Size = new Size(72, 23);
        _numDiskLimit.TabIndex = 1;
        _numDiskLimit.Value = new decimal(new int[] { 100, 0, 0, 0 });
        //
        // _lblDiskHint
        //
        _lblDiskHint.AutoSize = true;
        _lblDiskHint.Margin = new Padding(0, 0, 0, 8);
        _lblDiskHint.MaximumSize = new Size(470, 0);
        _lblDiskHint.Name = "_lblDiskHint";
        _lblDiskHint.TabIndex = 6;
        //
        // _rowButtons
        //
        _rowButtons.AutoSize = true;
        _rowButtons.Controls.Add(_btnCancel);
        _rowButtons.Controls.Add(_btnOk);
        _rowButtons.Dock = DockStyle.Bottom;
        _rowButtons.FlowDirection = FlowDirection.RightToLeft;
        _rowButtons.Name = "_rowButtons";
        _rowButtons.Padding = new Padding(0, 6, 0, 0);
        _rowButtons.TabIndex = 1;
        //
        // _btnCancel
        //
        _btnCancel.AutoSize = true;
        _btnCancel.DialogResult = DialogResult.Cancel;
        _btnCancel.Name = "_btnCancel";
        _btnCancel.Padding = new Padding(12, 4, 12, 4);
        _btnCancel.TabIndex = 0;
        resources.ApplyResources(_btnCancel, "_btnCancel");
        _btnCancel.UseVisualStyleBackColor = true;
        //
        // _btnOk
        //
        _btnOk.AutoSize = true;
        _btnOk.DialogResult = DialogResult.OK;
        _btnOk.Name = "_btnOk";
        _btnOk.Padding = new Padding(12, 4, 12, 4);
        _btnOk.TabIndex = 1;
        resources.ApplyResources(_btnOk, "_btnOk");
        _btnOk.UseVisualStyleBackColor = true;
        //
        // ExportOptionsDialog
        //
        AcceptButton = _btnOk;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        CancelButton = _btnCancel;
        ClientSize = new Size(500, 300);
        Controls.Add(_layout);
        Controls.Add(_rowButtons);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        MinimumSize = new Size(500, 0);
        Name = "ExportOptionsDialog";
        Padding = new Padding(14);
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        resources.ApplyResources(this, "$this");
        _layout.ResumeLayout(false);
        _layout.PerformLayout();
        _rowTime.ResumeLayout(false);
        _rowTime.PerformLayout();
        _rowPresets.ResumeLayout(false);
        _rowPresets.PerformLayout();
        _rowDisk.ResumeLayout(false);
        _rowDisk.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)_numDiskLimit).EndInit();
        _rowButtons.ResumeLayout(false);
        _rowButtons.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private TableLayoutPanel _layout;
    private FlowLayoutPanel _rowTime;
    private Label _lblStart;
    private TextBox _txtStart;
    private Label _lblEnd;
    private TextBox _txtEnd;
    private FlowLayoutPanel _rowPresets;
    private Button _btn5m;
    private Button _btnFull;
    private CheckBox _chkCopy;
    private CheckBox _chkNoAudio;
    private CheckBox _chkIncludeLowFps;
    private FlowLayoutPanel _rowDisk;
    private Label _lblDiskLimit;
    private NumericUpDown _numDiskLimit;
    private Label _lblDiskHint;
    private FlowLayoutPanel _rowButtons;
    private Button _btnCancel;
    private Button _btnOk;
}
