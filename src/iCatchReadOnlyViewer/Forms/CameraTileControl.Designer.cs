#nullable disable
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace iCatchReadOnlyViewer;

partial class CameraTileControl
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

    #region Component Designer generated code

    private void InitializeComponent()
    {
        var resources = new System.ComponentModel.ComponentResourceManager(typeof(CameraTileControl));
        _videoView = new VideoView();
        _lblEmpty = new Label();
        _header = new TableLayoutPanel();
        _lblTitle = new Label();
        _cmbProfile = new ComboBox();
        _btnZoom = new Button();
        ((ISupportInitialize)_videoView).BeginInit();
        _header.SuspendLayout();
        SuspendLayout();
        // 
        // _videoView
        // 
        _videoView.BackColor = Color.Black;
        _videoView.Dock = DockStyle.Fill;
        _videoView.Location = new Point(0, 99);
        _videoView.Margin = new Padding(3, 3, 3, 3);
        _videoView.MediaPlayer = null;
        _videoView.Name = "_videoView";
        _videoView.Size = new Size(873, 434);
        _videoView.TabIndex = 0;
        _videoView.Visible = false;
        // 
        // _lblEmpty
        // 
        _lblEmpty.BackColor = Color.FromArgb(14, 18, 26);
        _lblEmpty.Dock = DockStyle.Fill;
        _lblEmpty.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        _lblEmpty.ForeColor = Color.FromArgb(165, 178, 196);
        _lblEmpty.Location = new Point(0, 99);
        _lblEmpty.Margin = new Padding(3, 0, 3, 0);
        _lblEmpty.Name = "_lblEmpty";
        _lblEmpty.Size = new Size(873, 434);
        _lblEmpty.TabIndex = 1;
        resources.ApplyResources(_lblEmpty, "_lblEmpty");
        _lblEmpty.TextAlign = ContentAlignment.MiddleCenter;
        // 
        // _header
        // 
        _header.AutoSize = true;
        _header.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _header.BackColor = Color.FromArgb(26, 35, 48);
        _header.ColumnCount = 3;
        _header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _header.ColumnStyles.Add(new ColumnStyle());
        _header.ColumnStyles.Add(new ColumnStyle());
        _header.Controls.Add(_lblTitle, 0, 0);
        _header.Controls.Add(_cmbProfile, 1, 0);
        _header.Controls.Add(_btnZoom, 2, 0);
        _header.Dock = DockStyle.Top;
        _header.Location = new Point(0, 0);
        _header.Margin = new Padding(0);
        _header.MinimumSize = new Size(0, 42);
        _header.Name = "_header";
        _header.Padding = new Padding(6, 5, 6, 5);
        _header.RowCount = 1;
        _header.RowStyles.Add(new RowStyle());
        _header.Size = new Size(873, 99);
        _header.TabIndex = 2;
        // 
        // _lblTitle
        // 
        _lblTitle.AutoEllipsis = true;
        _lblTitle.Dock = DockStyle.Fill;
        _lblTitle.ForeColor = Color.White;
        _lblTitle.Location = new Point(6, 6);
        _lblTitle.Margin = new Padding(0, 2, 4, 2);
        _lblTitle.Name = "_lblTitle";
        _lblTitle.Size = new Size(100, 23);
        _lblTitle.TabIndex = 0;
        _lblTitle.Text = "CAM 00";
        _lblTitle.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _cmbProfile
        // 
        _cmbProfile.Anchor = AnchorStyles.Right;
        _cmbProfile.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbProfile.FormattingEnabled = true;
        _cmbProfile.Location = new Point(618, 38);
        _cmbProfile.Margin = new Padding(0, 2, 6, 2);
        _cmbProfile.Name = "_cmbProfile";
        _cmbProfile.Size = new Size(185, 22);
        _cmbProfile.TabIndex = 1;
        _cmbProfile.Visible = false;
        // 
        // _btnZoom
        // 
        _btnZoom.Anchor = AnchorStyles.Right;
        _btnZoom.AutoSize = true;
        _btnZoom.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _btnZoom.FlatStyle = FlatStyle.Flat;
        _btnZoom.ForeColor = Color.White;
        _btnZoom.Location = new Point(809, 35);
        _btnZoom.Margin = new Padding(0, 2, 0, 2);
        _btnZoom.MinimumSize = new Size(58, 28);
        _btnZoom.Name = "_btnZoom";
        _btnZoom.Padding = new Padding(8, 2, 8, 2);
        _btnZoom.Size = new Size(58, 28);
        _btnZoom.TabIndex = 2;
        resources.ApplyResources(_btnZoom, "_btnZoom");
        _btnZoom.UseVisualStyleBackColor = true;
        // 
        // CameraTileControl
        // 
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BorderStyle = BorderStyle.FixedSingle;
        Dock = DockStyle.Fill;
        Controls.Add(_videoView);
        Controls.Add(_lblEmpty);
        Controls.Add(_header);
        Margin = new Padding(4, 4, 4, 4);
        Name = "CameraTileControl";
        Size = new Size(873, 533);
        ((ISupportInitialize)_videoView).EndInit();
        _header.ResumeLayout(false);
        _header.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private LibVLCSharp.WinForms.VideoView _videoView;
    private Label _lblEmpty;
    private TableLayoutPanel _header;
    private Label _lblTitle;
    private ComboBox _cmbProfile;
    private Button _btnZoom;
}
