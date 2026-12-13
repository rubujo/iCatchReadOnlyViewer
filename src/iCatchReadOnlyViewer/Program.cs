namespace iCatchReadOnlyViewer;

internal static class Program
{
    // -----------------------------------------------------------------------------
    // Entry Point (.NET 11.0 + C# 15)
    // Verified Hardware: iCATCH KMQ-0428 (4-ch 5MP H.265/H.264 DVR)
    // -----------------------------------------------------------------------------
    [STAThread]
    internal static void Main()
    {
        var startupSettings = AppSettings.Load();
        Loc.Apply(startupSettings.Language);
        // 高 DPI：必須在建立任何視窗前以 API 設定 PerMonitorV2（csproj 的 ApplicationHighDpiMode 只在使用 ApplicationConfiguration.Initialize 時才生效，manifest 設定會觸發 WFO0003）。
        try { Application.SetHighDpiMode(HighDpiMode.PerMonitorV2); } catch (InvalidOperationException) { }
        ThemeManager.ApplyColorMode(startupSettings.ThemeMode);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

        Application.ThreadException += (_, e) => ReportUnhandled(Strings.Prog_UiThread, e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => ReportUnhandled(Strings.Prog_BackgroundThread, e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Debug.WriteLine($"[UnobservedTask] {e.Exception}");
            e.SetObserved();
        };

        try
        {
            Core.Initialize(ResolveLibVlcDirectory());
        }
        catch (Exception ex)
        {
            MessageBox.Show(Loc.F(Strings.Prog_LibVlcFailed, ex.Message), Strings.Prog_StartupFailedTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        Application.Run(new MainForm());
    }

    private static void ReportUnhandled(string source, Exception? ex)
    {
        Debug.WriteLine($"[Unhandled/{source}] {ex}");
        try { MessageBox.Show(ex?.Message ?? Strings.Prog_UnknownError, Strings.Prog_UnexpectedErrorTitle, MessageBoxButtons.OK, MessageBoxIcon.Error); } catch { }
    }

    internal static string? ResolveLibVlcDirectory()
    {
        string arch = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture switch
        {
            System.Runtime.InteropServices.Architecture.Arm64 => "arm64",
            System.Runtime.InteropServices.Architecture.X86 => "x86",
            _ => "x64",
        };

        string localDir = Path.Combine(AppContext.BaseDirectory, "libvlc", $"win-{arch}");
        if (File.Exists(Path.Combine(localDir, "libvlc.dll")))
            return localDir;

#if DEBUG
        // 僅開發時退回 NuGet 快取；Release 不從使用者可寫入的目錄載入原生 DLL（避免 DLL 植入）。
        string nugetRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".nuget", "packages", "videolan.libvlc.windows");
        if (Directory.Exists(nugetRoot))
        {
            var match = Directory.EnumerateDirectories(nugetRoot)
                .OrderDescending(StringComparer.OrdinalIgnoreCase)
                .Select(ver => Path.Combine(ver, "build", arch))
                .FirstOrDefault(dir => File.Exists(Path.Combine(dir, "libvlc.dll")));
            if (match is not null)
                return match;
        }
#endif
        return null;
    }
}
