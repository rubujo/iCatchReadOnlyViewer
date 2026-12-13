using System.Globalization;

namespace iCatchReadOnlyViewer.Resources;

/// <summary>多語系輔助：格式化字串與 UI 語言切換。預設（neutral）資源為繁體中文，另提供英文（en）。</summary>
public static class Loc
{
    public const string AutoLanguage = "auto";
    public const string TraditionalChinese = "zh-TW";
    public const string English = "en";

    /// <summary>以目前 UI 語言文化格式化（日期、月份名稱與介面語言一致）（資源字串使用 {0}、{1:N0} 等具名位置參數）。</summary>
    public static string F(string format, params object?[] args) => string.Format(CultureInfo.CurrentUICulture, format, args);

    public static string Normalize(string? language) => language switch
    {
        TraditionalChinese or English => language,
        _ => AutoLanguage
    };

    /// <summary>解析「自動」：系統語言為中文時用繁體中文，其餘使用英文。</summary>
    public static CultureInfo Resolve(string? language) => Normalize(language) switch
    {
        TraditionalChinese => CultureInfo.GetCultureInfo("zh-TW"),
        English => CultureInfo.GetCultureInfo("en"),
        _ => CultureInfo.InstalledUICulture.TwoLetterISOLanguageName.Equals("zh", StringComparison.OrdinalIgnoreCase)
            ? CultureInfo.GetCultureInfo("zh-TW")
            : CultureInfo.GetCultureInfo("en")
    };

    /// <summary>必須在建立任何表單之前呼叫。</summary>
    public static void Apply(string? language)
    {
        CultureInfo culture = Resolve(language);
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentUICulture = culture;
    }
}
