#nullable disable
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace iCatchReadOnlyViewer;

partial class FfmpegSettingsDialog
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
        var resources = new System.ComponentModel.ComponentResourceManager(typeof(FfmpegSettingsDialog));
        _lblResolved = new Label();
        _lblPath = new Label();
        _txtPath = new TextBox();
        _btnBrowse = new Button();
        _btnAuto = new Button();
        _btnTest = new Button();
        _lblStatus = new Label();
        _btnOk = new Button();
        _btnCancel = new Button();
        SuspendLayout();
        //
        // _lblResolved
        //
        _lblResolved.Location = new Point(14, 14);
        _lblResolved.Name = "_lblResolved";
        _lblResolved.Size = new Size(552, 40);
        _lblResolved.TabIndex = 0;
        //
        // _lblPath
        //
        _lblPath.Location = new Point(14, 62);
        _lblPath.Name = "_lblPath";
        _lblPath.Size = new Size(552, 23);
        _lblPath.TabIndex = 1;
        resources.ApplyResources(_lblPath, "_lblPath");
        //
        // _txtPath
        //
        _txtPath.Location = new Point(14, 88);
        _txtPath.Name = "_txtPath";
        _txtPath.Size = new Size(466, 23);
        _txtPath.TabIndex = 2;
        //
        // _btnBrowse
        //
        _btnBrowse.Location = new Point(486, 85);
        _btnBrowse.Name = "_btnBrowse";
        _btnBrowse.Size = new Size(80, 29);
        _btnBrowse.TabIndex = 3;
        resources.ApplyResources(_btnBrowse, "_btnBrowse");
        _btnBrowse.UseVisualStyleBackColor = true;
        //
        // _btnAuto
        //
        _btnAuto.Location = new Point(14, 124);
        _btnAuto.Name = "_btnAuto";
        _btnAuto.Size = new Size(130, 29);
        _btnAuto.TabIndex = 4;
        resources.ApplyResources(_btnAuto, "_btnAuto");
        _btnAuto.UseVisualStyleBackColor = true;
        //
        // _btnTest
        //
        _btnTest.Location = new Point(150, 124);
        _btnTest.Name = "_btnTest";
        _btnTest.Size = new Size(80, 29);
        _btnTest.TabIndex = 5;
        resources.ApplyResources(_btnTest, "_btnTest");
        _btnTest.UseVisualStyleBackColor = true;
        //
        // _lblStatus
        //
        _lblStatus.Location = new Point(14, 162);
        _lblStatus.Name = "_lblStatus";
        _lblStatus.Size = new Size(552, 38);
        _lblStatus.TabIndex = 6;
        //
        // _btnOk
        //
        _btnOk.DialogResult = DialogResult.OK;
        _btnOk.Location = new Point(402, 208);
        _btnOk.Name = "_btnOk";
        _btnOk.Size = new Size(76, 29);
        _btnOk.TabIndex = 7;
        resources.ApplyResources(_btnOk, "_btnOk");
        _btnOk.UseVisualStyleBackColor = true;
        //
        // _btnCancel
        //
        _btnCancel.DialogResult = DialogResult.Cancel;
        _btnCancel.Location = new Point(490, 208);
        _btnCancel.Name = "_btnCancel";
        _btnCancel.Size = new Size(76, 29);
        _btnCancel.TabIndex = 8;
        resources.ApplyResources(_btnCancel, "_btnCancel");
        _btnCancel.UseVisualStyleBackColor = true;
        //
        // FfmpegSettingsDialog
        //
        AcceptButton = _btnOk;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = _btnCancel;
        ClientSize = new Size(580, 252);
        Controls.Add(_lblResolved);
        Controls.Add(_lblPath);
        Controls.Add(_txtPath);
        Controls.Add(_btnBrowse);
        Controls.Add(_btnAuto);
        Controls.Add(_btnTest);
        Controls.Add(_lblStatus);
        Controls.Add(_btnOk);
        Controls.Add(_btnCancel);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "FfmpegSettingsDialog";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        resources.ApplyResources(this, "$this");
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label _lblResolved;
    private Label _lblPath;
    private TextBox _txtPath;
    private Button _btnBrowse;
    private Button _btnAuto;
    private Button _btnTest;
    private Label _lblStatus;
    private Button _btnOk;
    private Button _btnCancel;
}
