#nullable disable
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace iCatchReadOnlyViewer;

partial class ProfileNameDialog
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
        var resources = new System.ComponentModel.ComponentResourceManager(typeof(ProfileNameDialog));
        _lblName = new Label();
        _txtName = new TextBox();
        _btnOk = new Button();
        _btnCancel = new Button();
        SuspendLayout();
        //
        // _lblName
        //
        _lblName.Location = new Point(14, 14);
        _lblName.Name = "_lblName";
        _lblName.Size = new Size(336, 23);
        _lblName.TabIndex = 0;
        resources.ApplyResources(_lblName, "_lblName");
        //
        // _txtName
        //
        _txtName.Location = new Point(14, 38);
        _txtName.Name = "_txtName";
        _txtName.Size = new Size(336, 23);
        _txtName.TabIndex = 1;
        //
        // _btnOk
        //
        _btnOk.DialogResult = DialogResult.OK;
        _btnOk.Location = new Point(190, 74);
        _btnOk.Name = "_btnOk";
        _btnOk.Size = new Size(76, 23);
        _btnOk.TabIndex = 2;
        resources.ApplyResources(_btnOk, "_btnOk");
        _btnOk.UseVisualStyleBackColor = true;
        //
        // _btnCancel
        //
        _btnCancel.DialogResult = DialogResult.Cancel;
        _btnCancel.Location = new Point(274, 74);
        _btnCancel.Name = "_btnCancel";
        _btnCancel.Size = new Size(76, 23);
        _btnCancel.TabIndex = 3;
        resources.ApplyResources(_btnCancel, "_btnCancel");
        _btnCancel.UseVisualStyleBackColor = true;
        //
        // ProfileNameDialog
        //
        AcceptButton = _btnOk;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = _btnCancel;
        ClientSize = new Size(362, 108);
        Controls.Add(_lblName);
        Controls.Add(_txtName);
        Controls.Add(_btnOk);
        Controls.Add(_btnCancel);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "ProfileNameDialog";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        resources.ApplyResources(this, "$this");
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label _lblName;
    private TextBox _txtName;
    private Button _btnOk;
    private Button _btnCancel;
}
