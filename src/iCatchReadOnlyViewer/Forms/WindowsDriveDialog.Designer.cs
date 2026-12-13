#nullable disable
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace iCatchReadOnlyViewer;

partial class WindowsDriveDialog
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
        var resources = new System.ComponentModel.ComponentResourceManager(typeof(WindowsDriveDialog));
        _listBox = new ListBox();
        _lblInfo = new Label();
        _bottomBar = new FlowLayoutPanel();
        _btnCancel = new Button();
        _btnOk = new Button();
        _btnRefresh = new Button();
        _bottomBar.SuspendLayout();
        SuspendLayout();
        // 
        // _listBox
        // 
        _listBox.Dock = DockStyle.Fill;
        _listBox.FormattingEnabled = true;
        _listBox.IntegralHeight = false;
        _listBox.Location = new Point(12, 35);
        _listBox.Margin = new Padding(3, 3, 3, 3);
        _listBox.Name = "_listBox";
        _listBox.Size = new Size(640, 250);
        _listBox.TabIndex = 0;
        // 
        // _lblInfo
        // 
        _lblInfo.AutoSize = true;
        _lblInfo.Dock = DockStyle.Top;
        _lblInfo.Location = new Point(12, 12);
        _lblInfo.Margin = new Padding(3, 0, 3, 0);
        _lblInfo.MaximumSize = new Size(480, 0);
        _lblInfo.Name = "_lblInfo";
        _lblInfo.Padding = new Padding(0, 0, 0, 8);
        _lblInfo.Size = new Size(0, 23);
        _lblInfo.TabIndex = 1;
        // 
        // _bottomBar
        // 
        _bottomBar.AutoSize = true;
        _bottomBar.Controls.Add(_btnCancel);
        _bottomBar.Controls.Add(_btnOk);
        _bottomBar.Controls.Add(_btnRefresh);
        _bottomBar.Dock = DockStyle.Bottom;
        _bottomBar.FlowDirection = FlowDirection.RightToLeft;
        _bottomBar.Location = new Point(12, 286);
        _bottomBar.Margin = new Padding(3, 3, 3, 3);
        _bottomBar.Name = "_bottomBar";
        _bottomBar.Padding = new Padding(0, 8, 0, 0);
        _bottomBar.Size = new Size(640, 43);
        _bottomBar.TabIndex = 2;
        // 
        // _btnCancel
        // 
        _btnCancel.AutoSize = true;
        _btnCancel.DialogResult = DialogResult.Cancel;
        _btnCancel.Location = new Point(562, 11);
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
        _btnOk.Location = new Point(446, 11);
        _btnOk.Margin = new Padding(3, 3, 3, 3);
        _btnOk.Name = "_btnOk";
        _btnOk.Size = new Size(109, 29);
        _btnOk.TabIndex = 1;
        resources.ApplyResources(_btnOk, "_btnOk");
        _btnOk.UseVisualStyleBackColor = true;
        // 
        // _btnRefresh
        // 
        _btnRefresh.AutoSize = true;
        _btnRefresh.Location = new Point(361, 11);
        _btnRefresh.Margin = new Padding(3, 3, 3, 3);
        _btnRefresh.Name = "_btnRefresh";
        _btnRefresh.Size = new Size(79, 29);
        _btnRefresh.TabIndex = 2;
        resources.ApplyResources(_btnRefresh, "_btnRefresh");
        _btnRefresh.UseVisualStyleBackColor = true;
        // 
        // WindowsDriveDialog
        // 
        AcceptButton = _btnOk;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = _btnCancel;
        ClientSize = new Size(662, 333);
        Controls.Add(_listBox);
        Controls.Add(_lblInfo);
        Controls.Add(_bottomBar);
        Margin = new Padding(3, 3, 3, 3);
        MinimumSize = new Size(520, 300);
        Name = "WindowsDriveDialog";
        Padding = new Padding(12, 12, 12, 12);
        StartPosition = FormStartPosition.CenterParent;
        resources.ApplyResources(this, "$this");
        _bottomBar.ResumeLayout(false);
        _bottomBar.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private ListBox _listBox;
    private Label _lblInfo;
    private FlowLayoutPanel _bottomBar;
    private Button _btnCancel;
    private Button _btnOk;
    private Button _btnRefresh;
}
