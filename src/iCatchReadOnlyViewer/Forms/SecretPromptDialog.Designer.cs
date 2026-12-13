#nullable disable
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace iCatchReadOnlyViewer;

partial class SecretPromptDialog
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
        var resources = new System.ComponentModel.ComponentResourceManager(typeof(SecretPromptDialog));
        _lblPrompt = new Label();
        _txtSecret = new TextBox();
        _chkShow = new CheckBox();
        _chkRemember = new CheckBox();
        _btnOk = new Button();
        _btnCancel = new Button();
        SuspendLayout();
        //
        // _lblPrompt
        //
        _lblPrompt.AutoEllipsis = true;
        _lblPrompt.Location = new Point(14, 14);
        _lblPrompt.Name = "_lblPrompt";
        _lblPrompt.Size = new Size(396, 23);
        _lblPrompt.TabIndex = 0;
        //
        // _txtSecret
        //
        _txtSecret.Location = new Point(14, 42);
        _txtSecret.Name = "_txtSecret";
        _txtSecret.Size = new Size(326, 23);
        _txtSecret.TabIndex = 1;
        _txtSecret.UseSystemPasswordChar = true;
        //
        // _chkShow
        //
        _chkShow.AutoSize = true;
        _chkShow.Location = new Point(346, 44);
        _chkShow.Name = "_chkShow";
        _chkShow.TabIndex = 2;
        resources.ApplyResources(_chkShow, "_chkShow");
        _chkShow.UseVisualStyleBackColor = true;
        //
        // _chkRemember
        //
        _chkRemember.AutoSize = true;
        _chkRemember.Location = new Point(14, 76);
        _chkRemember.Name = "_chkRemember";
        _chkRemember.TabIndex = 3;
        resources.ApplyResources(_chkRemember, "_chkRemember");
        _chkRemember.UseVisualStyleBackColor = true;
        //
        // _btnOk
        //
        _btnOk.DialogResult = DialogResult.OK;
        _btnOk.Location = new Point(248, 112);
        _btnOk.Name = "_btnOk";
        _btnOk.Size = new Size(78, 23);
        _btnOk.TabIndex = 4;
        resources.ApplyResources(_btnOk, "_btnOk");
        _btnOk.UseVisualStyleBackColor = true;
        //
        // _btnCancel
        //
        _btnCancel.DialogResult = DialogResult.Cancel;
        _btnCancel.Location = new Point(332, 112);
        _btnCancel.Name = "_btnCancel";
        _btnCancel.Size = new Size(78, 23);
        _btnCancel.TabIndex = 5;
        resources.ApplyResources(_btnCancel, "_btnCancel");
        _btnCancel.UseVisualStyleBackColor = true;
        //
        // SecretPromptDialog
        //
        AcceptButton = _btnOk;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = _btnCancel;
        ClientSize = new Size(422, 158);
        Controls.Add(_lblPrompt);
        Controls.Add(_txtSecret);
        Controls.Add(_chkShow);
        Controls.Add(_chkRemember);
        Controls.Add(_btnOk);
        Controls.Add(_btnCancel);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "SecretPromptDialog";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Icon = (Icon)resources.GetObject("$this.Icon")!;
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label _lblPrompt;
    private TextBox _txtSecret;
    private CheckBox _chkShow;
    private CheckBox _chkRemember;
    private Button _btnOk;
    private Button _btnCancel;
}
