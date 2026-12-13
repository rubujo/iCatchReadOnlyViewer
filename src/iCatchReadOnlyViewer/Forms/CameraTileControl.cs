namespace iCatchReadOnlyViewer;

/// <summary>單一攝影機預覽圖磚：標題列（畫質選擇、放大按鈕）＋影像／無影像提示。</summary>
public sealed partial class CameraTileControl : UserControl
{
    public CameraTileControl()
    {
        InitializeComponent();
    }

    public CameraTileControl(int camera) : this()
    {
        Camera = camera;
        _lblTitle.Text = $"CAM {camera:D2}";
        _cmbProfile.AccessibleName = Loc.F(Strings.Tile_StreamFormat, camera);
    }

    public int Camera { get; }

    public Control Header => _header;
    public Label TitleLabel => _lblTitle;
    public ComboBox ProfileSelector => _cmbProfile;
    public Button ZoomButton => _btnZoom;
    public Label EmptyLabel => _lblEmpty;
    public LibVLCSharp.WinForms.VideoView View => _videoView;
}
