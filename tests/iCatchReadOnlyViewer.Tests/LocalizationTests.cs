using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;
using iCatchReadOnlyViewer.Resources;

namespace iCatchReadOnlyViewer.Tests;

public class LocalizationTests
{
    private static readonly string ProjectDir = FindProjectDir();

    private static string FindProjectDir()
    {
        string? dir = AppContext.BaseDirectory;
        while (dir is not null && !File.Exists(Path.Combine(dir, "iCatchReadOnlyViewer.slnx"))) dir = Path.GetDirectoryName(dir);
        return Path.Combine(dir ?? throw new InvalidOperationException("slnx not found"), "src", "iCatchReadOnlyViewer");
    }

    private static Dictionary<string, string> ReadResx(string path)
    {
        var d = new Dictionary<string, string>();
        // 檔案參照（例如 $this.Icon 指向 .ico）不隨語言變動，只在中性 resx 出現，這裡不載入也不比對。
        using var r = new System.Resources.ResXResourceReader(path) { UseResXDataNodes = true };
        foreach (System.Collections.DictionaryEntry e in r)
        {
            var node = (System.Resources.ResXDataNode)e.Value!;
            if (node.FileRef is not null) continue;
            d[(string)e.Key] = node.GetValue((System.ComponentModel.Design.ITypeResolutionService?)null) is string s ? s : $"<{node.GetValueTypeName((System.ComponentModel.Design.ITypeResolutionService?)null)}>";
        }
        return d;
    }

    public static IEnumerable<object[]> ResxPairs()
    {
        string root = FindProjectDir();
        foreach (string neutral in Directory.EnumerateFiles(root, "*.resx", SearchOption.AllDirectories)
                     .Where(p => !p.EndsWith(".en.resx") && !p.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)))
        {
            string en = Path.ChangeExtension(neutral, ".en.resx");
            if (File.Exists(en)) yield return [Path.GetRelativePath(root, neutral)];
        }
    }

    [Theory]
    [MemberData(nameof(ResxPairs))]
    public void EnglishResx_HasSameKeysAndPlaceholders(string relative)
    {
        string neutralPath = Path.Combine(ProjectDir, relative);
        var zh = ReadResx(neutralPath);
        var en = ReadResx(Path.ChangeExtension(neutralPath, ".en.resx"));
        Assert.Equal(zh.Keys.Order(), en.Keys.Order());
        var ph = new Regex(@"\{(\d+)(?::[^}]*)?\}");
        foreach (var (key, value) in zh)
        {
            var a = ph.Matches(value).Select(m => m.Groups[1].Value).Distinct().Order().ToArray();
            var b = ph.Matches(en[key]).Select(m => m.Groups[1].Value).Distinct().Order().ToArray();
            Assert.True(a.SequenceEqual(b), $"{relative}:{key} placeholders differ: [{string.Join(',', a)}] vs [{string.Join(',', b)}]");
            Assert.False(string.IsNullOrWhiteSpace(en[key]), $"{relative}:{key} English text is empty");
        }
    }

    [Fact]
    public void EveryStringsProperty_ResolvesInBothLanguages()
    {
        var props = typeof(Strings).GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(p => p.PropertyType == typeof(string)).ToList();
        Assert.True(props.Count > 200);
        foreach (var culture in new[] { "zh-TW", "en" })
        {
            Strings.Culture = CultureInfo.GetCultureInfo(culture);
            try
            {
                foreach (var p in props) Assert.False(string.IsNullOrEmpty((string?)p.GetValue(null)), $"{culture}:{p.Name}");
            }
            finally { Strings.Culture = null; }
        }
    }

    [Fact]
    public void EnglishCulture_ReturnsEnglish_ChineseCultureReturnsChinese()
    {
        Strings.Culture = CultureInfo.GetCultureInfo("en");
        Assert.Equal("Cancelled", Strings.Job_Cancelled);
        Strings.Culture = CultureInfo.GetCultureInfo("zh-TW");
        Assert.Equal("已取消", Strings.Job_Cancelled);
        Strings.Culture = null;
    }

    [Theory]
    [InlineData("zh-TW", "zh-TW")]
    [InlineData("en", "en")]
    public void Resolve_ExplicitLanguage(string setting, string expected)
        => Assert.Equal(expected, Loc.Resolve(setting).Name);

    [Fact]
    public void Normalize_UnknownFallsBackToAuto()
    {
        Assert.Equal(Loc.AutoLanguage, Loc.Normalize("fr"));
        Assert.Equal(Loc.AutoLanguage, Loc.Normalize(null));
    }

    [Fact]
    public void Format_UsesPositionalArguments()
    {
        var old = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        try { Assert.Equal("Reading the 16 MiB index region from X...", Loc.F("Reading the 16 MiB index region from {0}...", "X")); }
        finally { CultureInfo.CurrentCulture = old; }
    }
}
