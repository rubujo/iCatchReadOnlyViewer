namespace iCatchReadOnlyViewer;

/// <summary>SSH 驗證用的密碼 / 私鑰密碼輸入對話框。</summary>
public sealed partial class SecretPromptDialog : Form
{
    public SecretPromptDialog(string title, string prompt, bool mask, bool allowRemember)
    {
        InitializeComponent();
        Text = title;
        _lblPrompt.Text = prompt;
        _txtSecret.UseSystemPasswordChar = mask;
        _chkShow.Visible = mask;
        _chkRemember.Visible = allowRemember;
        if (!mask)
            _txtSecret.Width = 396;
        if (!allowRemember)
        {
            _btnOk.Top = _btnCancel.Top = 84;
            ClientSize = new Size(ClientSize.Width, 128);
        }
        _chkShow.CheckedChanged += (_, _) => _txtSecret.UseSystemPasswordChar = !_chkShow.Checked;
        ThemeManager.ApplyTheme(this);
    }

    public string Secret => _txtSecret.Text;
    public bool Remember => _chkRemember.Visible && _chkRemember.Checked;
}
