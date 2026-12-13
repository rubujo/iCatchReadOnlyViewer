using System.Drawing;

namespace iCatchReadOnlyViewer.Tests;

/// <summary>所有 Form 都必須使用專案圖示 icatch-dvr.ico（由 Designer 資源 $this.Icon 設定）。</summary>
public class FormIconTests
{
    private static string IcoPath()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
        {
            string p = Path.Combine(d.FullName, "src", "iCatchReadOnlyViewer", "icatch-dvr.ico");
            if (File.Exists(p)) return p;
        }
        throw new FileNotFoundException("icatch-dvr.ico");
    }

    private static byte[] Pixels(Icon icon)
    {
        using var bmp = icon.ToBitmap();
        var ms = new MemoryStream();
        bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
        return ms.ToArray();
    }

    private static T OnSta<T>(Func<T> f)
    {
        T? result = default; Exception? error = null;
        var t = new Thread(() => { try { result = f(); } catch (Exception ex) { error = ex; } });
        t.SetApartmentState(ApartmentState.STA);
        t.Start(); t.Join();
        if (error is not null) throw new InvalidOperationException(error.Message, error);
        return result!;
    }

    [Fact]
    public void EveryForm_UsesProjectIcon()
    {
        byte[] expected;
        using (var ico = new Icon(IcoPath(), new Size(32, 32))) expected = Pixels(ico);

        var results = OnSta(() =>
        {
            var settings = new AppSettings();
            var entry = new HourEntry(TestData.Hour, DateTimeOffset.FromUnixTimeSeconds(TestData.Hour).ToOffset(ICatchParser.TaipeiOffset), 0, 0, -1);
            using var owner = new Form();
            var forms = new List<(string Name, Form Form)>
            {
                (nameof(ExportOptionsDialog), new ExportOptionsDialog(entry, 0, settings)),
                (nameof(FfmpegSettingsDialog), new FfmpegSettingsDialog(settings)),
                (nameof(ProfileNameDialog), new ProfileNameDialog("x")),
                (nameof(SecretPromptDialog), new SecretPromptDialog("t", "p", true, false)),
                (nameof(SshConnectionDialog), new SshConnectionDialog(owner, settings)),
                (nameof(WindowsDriveDialog), new WindowsDriveDialog()),
            };
            var list = new List<(string, byte[]?)>
            {
                // 對照組：未設定圖示的普通 Form 不應與專案圖示相同，確保下面的比對確實有鑑別力。
                ("(plain Form)", owner.Icon is null ? null : Pixels(owner.Icon)),
            };
            foreach (var (name, f) in forms)
            {
                using (f) list.Add((name, f.Icon is null ? null : Pixels(f.Icon)));
            }
            return list;
        });

        Assert.Equal(7, results.Count);
        Assert.False(results[0].Item2 is { } plain && expected.AsSpan().SequenceEqual(plain), "對照組不應與專案圖示相同");
        foreach (var (name, px) in results.Skip(1))
        {
            Assert.True(px is not null, $"{name} 沒有圖示");
            Assert.True(expected.AsSpan().SequenceEqual(px), $"{name} 的圖示不是 icatch-dvr.ico");
        }
    }
}
