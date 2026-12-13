using System.Diagnostics;

namespace iCatchReadOnlyViewer;

/// <summary>尋找 ffmpeg.exe：設定路徑 → 程式目錄 → PATH → winget 安裝位置。</summary>
internal static class FfmpegLocator
{
    /// <summary>依序尋找，回傳路徑與來源（來源為 null 表示找不到）。</summary>
    public static (string? Path, FfmpegSource Source) Resolve(string? configured)
    {
        if (!string.IsNullOrWhiteSpace(configured) && File.Exists(configured))
            return (configured, FfmpegSource.Configured);

        string localExe = System.IO.Path.Combine(AppContext.BaseDirectory, "ffmpeg.exe");
        if (File.Exists(localExe)) return (localExe, FfmpegSource.AppFolder);

        string? pathEnv = Environment.GetEnvironmentVariable("PATH");
        if (!string.IsNullOrWhiteSpace(pathEnv))
        {
            foreach (string dir in pathEnv.Split(System.IO.Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                string candidate;
                try { candidate = System.IO.Path.Combine(dir, "ffmpeg.exe"); }
                catch (ArgumentException) { continue; }
                if (File.Exists(candidate)) return (candidate, FfmpegSource.PathEnv);
            }
        }

        string wingetPkgs = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WinGet", "Packages");
        if (Directory.Exists(wingetPkgs))
        {
            try
            {
                string? found = Directory.EnumerateFiles(wingetPkgs, "ffmpeg.exe", SearchOption.AllDirectories).FirstOrDefault();
                if (found is not null) return (found, FfmpegSource.Winget);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        return (null, FfmpegSource.None);
    }

    /// <summary>執行 <c>ffmpeg -version</c>，回傳第一行（失敗回傳 null 與錯誤訊息）。</summary>
    public static async Task<(string? FirstLine, string? Error)> TestAsync(string exePath, CancellationToken ct = default)
    {
        try
        {
            var psi = new ProcessStartInfo(exePath, "-hide_banner -version")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var p = Process.Start(psi);
            if (p is null) return (null, "process start failed");
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(8));
            try
            {
                string first = (await p.StandardOutput.ReadLineAsync(cts.Token))?.Trim() ?? "";
                await p.WaitForExitAsync(cts.Token);
                return string.IsNullOrEmpty(first) ? (null, "no output") : (first, null);
            }
            catch (OperationCanceledException)
            {
                try { p.Kill(entireProcessTree: true); } catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception) { }
                return (null, "timeout");
            }
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
        {
            return (null, ex.Message);
        }
    }
}

internal enum FfmpegSource { None, Configured, AppFolder, PathEnv, Winget }
