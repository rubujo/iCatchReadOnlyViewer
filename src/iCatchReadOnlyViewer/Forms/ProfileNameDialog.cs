namespace iCatchReadOnlyViewer;

/// <summary>要求使用者輸入 SSH 設定檔名稱的小型對話框。</summary>
public sealed partial class ProfileNameDialog : Form
{
    public ProfileNameDialog(string initialName)
    {
        InitializeComponent();
        _txtName.Text = initialName;
        ThemeManager.ApplyTheme(this);
    }

    public string ProfileName => _txtName.Text;
}
