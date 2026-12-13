namespace iCatchReadOnlyViewer;

public sealed record ThemePalette(
    bool IsDark,
    Color FormBack,
    Color Surface,
    Color SurfaceAlt,
    Color ControlBack,
    Color InputBack,
    Color TextPrimary,
    Color TextMuted,
    Color Border,
    Color CalWeekday,
    Color CalEmptyBack,
    Color CalEmptyFore,
    Color CalEmptyBorder,
    Color CalSelectedBack,
    Color CalSelectedFore,
    Color CalSelectedBorder,
    Color CalRecoveredBack,
    Color CalRecoveredFore,
    Color CalRecoveredBorder,
    Color CalNormalBack,
    Color CalNormalFore,
    Color CalNormalBorder,
    Color HourActiveBack,
    Color HourActiveFore,
    Color HourActiveBorder,
    Color HourNormalBack,
    Color HourNormalFore,
    Color HourNormalBorder,
    Color SourceIdleBack,
    Color SourceIdleFore,
    Color SourceLoadedBack,
    Color SourceLoadedFore,
    Color TileHeaderBack,
    Color TileHeaderFore,
    Color TileButtonBack,
    Color TileButtonBorder,
    Color WarningFore);

public static class ThemeManager
{
    public static readonly ThemePalette DarkPalette = new(
        IsDark: true,
        FormBack: Color.FromArgb(24, 29, 38),
        Surface: Color.FromArgb(32, 39, 50),
        SurfaceAlt: Color.FromArgb(38, 46, 58),
        ControlBack: Color.FromArgb(44, 53, 68),
        InputBack: Color.FromArgb(30, 36, 46),
        TextPrimary: Color.FromArgb(236, 241, 248),
        TextMuted: Color.FromArgb(185, 196, 212),
        Border: Color.FromArgb(72, 84, 104),
        CalWeekday: Color.FromArgb(200, 210, 224),
        CalEmptyBack: Color.FromArgb(44, 51, 63),
        CalEmptyFore: Color.FromArgb(185, 196, 212),
        CalEmptyBorder: Color.FromArgb(78, 90, 110),
        CalSelectedBack: Color.FromArgb(166, 233, 211),
        CalSelectedFore: Color.FromArgb(16, 39, 33),
        CalSelectedBorder: Color.FromArgb(166, 233, 211),
        CalRecoveredBack: Color.FromArgb(52, 82, 138),
        CalRecoveredFore: Color.White,
        CalRecoveredBorder: Color.FromArgb(86, 122, 186),
        CalNormalBack: Color.FromArgb(30, 88, 72),
        CalNormalFore: Color.White,
        CalNormalBorder: Color.FromArgb(52, 126, 105),
        HourActiveBack: Color.FromArgb(166, 233, 211),
        HourActiveFore: Color.FromArgb(16, 39, 33),
        HourActiveBorder: Color.FromArgb(166, 233, 211),
        HourNormalBack: Color.FromArgb(40, 56, 78),
        HourNormalFore: Color.FromArgb(236, 241, 248),
        HourNormalBorder: Color.FromArgb(82, 100, 124),
        SourceIdleBack: Color.FromArgb(38, 43, 52),
        SourceIdleFore: Color.FromArgb(195, 205, 220),
        SourceLoadedBack: Color.FromArgb(28, 56, 48),
        SourceLoadedFore: Color.FromArgb(166, 233, 211),
        TileHeaderBack: Color.FromArgb(26, 35, 48),
        TileHeaderFore: Color.FromArgb(240, 244, 250),
        TileButtonBack: Color.FromArgb(42, 54, 72),
        TileButtonBorder: Color.FromArgb(78, 92, 114),
        WarningFore: Color.FromArgb(255, 196, 102));

    public static readonly ThemePalette LightPalette = new(
        IsDark: false,
        FormBack: Color.FromArgb(246, 248, 251),
        Surface: Color.FromArgb(255, 255, 255),
        SurfaceAlt: Color.FromArgb(238, 242, 247),
        ControlBack: Color.FromArgb(255, 255, 255),
        InputBack: Color.FromArgb(255, 255, 255),
        TextPrimary: Color.FromArgb(22, 28, 36),
        TextMuted: Color.FromArgb(70, 82, 98),
        Border: Color.FromArgb(185, 196, 212),
        CalWeekday: Color.FromArgb(50, 60, 75),
        CalEmptyBack: Color.FromArgb(234, 239, 246),
        CalEmptyFore: Color.FromArgb(70, 82, 98),
        CalEmptyBorder: Color.FromArgb(185, 196, 212),
        CalSelectedBack: Color.FromArgb(10, 92, 72),
        CalSelectedFore: Color.White,
        CalSelectedBorder: Color.FromArgb(8, 72, 56),
        CalRecoveredBack: Color.FromArgb(214, 232, 255),
        CalRecoveredFore: Color.FromArgb(18, 52, 118),
        CalRecoveredBorder: Color.FromArgb(115, 162, 230),
        CalNormalBack: Color.FromArgb(212, 239, 228),
        CalNormalFore: Color.FromArgb(16, 56, 44),
        CalNormalBorder: Color.FromArgb(120, 185, 162),
        HourActiveBack: Color.FromArgb(10, 92, 72),
        HourActiveFore: Color.White,
        HourActiveBorder: Color.FromArgb(8, 72, 56),
        HourNormalBack: Color.FromArgb(255, 255, 255),
        HourNormalFore: Color.FromArgb(22, 28, 36),
        HourNormalBorder: Color.FromArgb(175, 188, 205),
        SourceIdleBack: Color.FromArgb(234, 239, 246),
        SourceIdleFore: Color.FromArgb(48, 58, 72),
        SourceLoadedBack: Color.FromArgb(214, 240, 229),
        SourceLoadedFore: Color.FromArgb(16, 68, 52),
        TileHeaderBack: Color.FromArgb(230, 236, 244),
        TileHeaderFore: Color.FromArgb(22, 28, 36),
        TileButtonBack: Color.FromArgb(255, 255, 255),
        TileButtonBorder: Color.FromArgb(175, 188, 205),
        WarningFore: Color.FromArgb(168, 82, 0));

    public static string CurrentMode { get; private set; } = "system";

    public static string NormalizeMode(string? mode) => mode?.Trim().ToLowerInvariant() switch
    {
        "dark" => "dark",
        "light" => "light",
        _ => "system"
    };

    public static bool IsSystemDark()
    {
        try
        {
            object? val = Microsoft.Win32.Registry.GetValue(
                @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                "AppsUseLightTheme",
                1);
            if (val is int i) return i == 0;
        }
        catch { }
        return false;
    }

    public static ThemePalette GetPalette(string? mode = null)
    {
        string m = NormalizeMode(mode ?? CurrentMode);
        bool dark = m switch
        {
            "dark" => true,
            "light" => false,
            _ => IsSystemDark()
        };
        return dark ? DarkPalette : LightPalette;
    }

    public static void ApplyColorMode(string? mode)
    {
        CurrentMode = NormalizeMode(mode);
#pragma warning disable WFO5001
        try
        {
            Application.SetColorMode(CurrentMode switch
            {
                "dark" => SystemColorMode.Dark,
                "light" => SystemColorMode.Classic,
                _ => SystemColorMode.System
            });
        }
        catch { }
#pragma warning restore WFO5001
    }

    public static ThemePalette ApplyTheme(Control root, string? mode = null)
    {
        var palette = GetPalette(mode);
        ApplyControlTree(root, palette);
        return palette;
    }

    public static void ApplyControlTree(Control ctrl, ThemePalette p)
    {
        if (ctrl is VideoView)
        {
            ctrl.BackColor = Color.Black;
            return;
        }

        switch (ctrl)
        {
            case Form:
                ctrl.BackColor = p.FormBack;
                ctrl.ForeColor = p.TextPrimary;
                break;
            case FlowLayoutPanel or TableLayoutPanel or Panel:
                ctrl.BackColor = p.Surface;
                ctrl.ForeColor = p.TextPrimary;
                break;
            case Button btn:
                btn.BackColor = p.ControlBack;
                btn.ForeColor = p.TextPrimary;
                if (btn.FlatStyle == FlatStyle.Flat)
                    btn.FlatAppearance.BorderColor = p.Border;
                break;
            case TextBox or ComboBox or ListBox or ListView:
                ctrl.BackColor = p.InputBack;
                ctrl.ForeColor = p.TextPrimary;
                break;
            case DateTimePicker dtp:
                dtp.BackColor = p.InputBack;
                dtp.ForeColor = p.TextPrimary;
                dtp.CalendarMonthBackground = p.Surface;
                dtp.CalendarForeColor = p.TextPrimary;
                dtp.CalendarTitleBackColor = p.SurfaceAlt;
                dtp.CalendarTitleForeColor = p.TextPrimary;
                break;
            case TrackBar tb:
                tb.BackColor = p.Surface;
                break;
            case CheckBox or Label:
                ctrl.BackColor = Color.Transparent;
                ctrl.ForeColor = p.TextPrimary;
                break;
            default:
                ctrl.ForeColor = p.TextPrimary;
                break;
        }

        foreach (Control child in ctrl.Controls)
            ApplyControlTree(child, p);
    }
}
