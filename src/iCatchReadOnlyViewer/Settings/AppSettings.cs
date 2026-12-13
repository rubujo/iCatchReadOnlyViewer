namespace iCatchReadOnlyViewer;

public sealed record RecentSourceEntry(string Kind, string Label, string TargetOrPath, string Device = "", string Model = "", long SizeBytes = 0, SshAuthMode AuthMode = SshAuthMode.Auto, string? PrivateKeyPath = null);

public sealed class AppSettings
{
    public string ThemeMode { get; set; } = "system";
    /// <summary>UI 語言："auto"（依系統）、"zh-TW"、"en"。變更後需重新啟動才完整套用。</summary>
    public string Language { get; set; } = Loc.AutoLanguage;
    public string LastSshTarget { get; set; } = "";
    public string? FfmpegPath { get; set; }
    public string? LastExportDir { get; set; }
    public int MaxDiskUsagePercent { get; set; } = 85;
    public List<RecentSourceEntry> RecentSources { get; set; } = [];
    public List<SshProfile> SshProfiles { get; set; } = [];
    public Dictionary<string, string> SavedSshSecrets { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>已信任的 SSH 主機指紋（key: host:port|演算法；value: SHA256:...），用於偵測中間人攻擊。</summary>
    public Dictionary<string, string> KnownHostFingerprints { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    private readonly Lock _saveLock = new();

    private static string KnownHostKey(string host, int port, string keyName) => $"{host.Trim().ToLowerInvariant()}:{port}|{keyName}";

    public string? GetKnownHostFingerprint(string host, int port, string keyName)
    {
        lock (_saveLock)
            return KnownHostFingerprints.TryGetValue(KnownHostKey(host, port, keyName), out var fp) ? fp : null;
    }

    public void SetKnownHostFingerprint(string host, int port, string keyName, string fingerprint)
    {
        lock (_saveLock)
            KnownHostFingerprints[KnownHostKey(host, port, keyName)] = fingerprint;
        Save();
    }

    public static string NormalizeSshSecretKey(string destination)
    {
        var (host, port, user) = SshDiskSource.ParseTarget(destination);
        return $"{user}@{host}:{port}";
    }

    public string? GetSavedSshSecret(string destination)
    {
        if (string.IsNullOrWhiteSpace(destination)) return null;
        string key = NormalizeSshSecretKey(destination);
        string? enc;
        lock (_saveLock)
            SavedSshSecrets.TryGetValue(key, out enc);
        if (!string.IsNullOrEmpty(enc))
        {
            string plain = SshSecretProtector.Unprotect(enc, out bool legacy);
            if (!string.IsNullOrEmpty(plain))
            {
                if (legacy) SetSavedSshSecret(destination, plain); // 舊格式自動升級為含 entropy 的新格式
                return plain;
            }
        }
        return null;
    }

    public void SetSavedSshSecret(string destination, string? secret)
    {
        if (string.IsNullOrWhiteSpace(destination)) return;
        string key = NormalizeSshSecretKey(destination);
        lock (_saveLock)
        {
            if (string.IsNullOrEmpty(secret))
                SavedSshSecrets.Remove(key);
            else
                SavedSshSecrets[key] = SshSecretProtector.Protect(secret);
        }
        Save();
    }

    private static string SettingsPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "iCatchDvrViewer",
        "settings.json");

    public static AppSettings Load()
    {
        string path = SettingsPath;
        try
        {
            if (File.Exists(path))
                return (JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path)) ?? new()).Sanitize();
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            // 設定檔毀損：先備份，避免下一次 Save 直接覆蓋掉使用者的設定檔／密碼紀錄。
            try { File.Copy(path, path + ".corrupt-" + DateTime.Now.ToString("yyyyMMddHHmmss", System.Globalization.CultureInfo.InvariantCulture), overwrite: true); } catch { }
        }
        return new();
    }

    /// <summary>
    /// 修正反序列化後的狀態：JSON 中的 null 會把集合／字串屬性設成 null，
    /// 而 System.Text.Json 也會以預設（區分大小寫）比較器重建字典，導致主機／密碼鍵值比對失準。
    /// </summary>
    internal AppSettings Sanitize()
    {
        lock (_saveLock)
        {
            ThemeMode ??= "system";
            Language = Loc.Normalize(Language);
            LastSshTarget ??= "";
            RecentSources = RecentSources is null ? [] : [.. RecentSources.Where(r => r is not null)];
            SshProfiles = SshProfiles is null ? [] : [.. SshProfiles.Where(p => p is not null)];
            SavedSshSecrets = ToIgnoreCase(SavedSshSecrets);
            KnownHostFingerprints = ToIgnoreCase(KnownHostFingerprints);
        }
        return this;

        static Dictionary<string, string> ToIgnoreCase(Dictionary<string, string>? src)
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (src is null) return d;
            foreach (var (k, v) in src)
                if (k is not null && v is not null) d[k] = v;
            return d;
        }
    }

    private static readonly JsonSerializerOptions s_saveOptions = new() { WriteIndented = true };

    public void Save()
    {
        lock (_saveLock)
        {
            string tmp = "";
            try
            {
                string path = SettingsPath;
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                tmp = path + ".tmp";
                File.WriteAllText(tmp, SerializeWithRetry());
                File.Move(tmp, path, overwrite: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
            {
                Debug.WriteLine($"[AppSettings] 儲存失敗：{ex.Message}");
                try { if (tmp.Length > 0 && File.Exists(tmp)) File.Delete(tmp); } catch { }
            }
        }
    }

    /// <summary>
    /// UI 執行緒可能同時修改 <see cref="SshProfiles"/> 等集合（它們不在鎖內），
    /// 而 Save 可能由 SSH 背景執行緒觸發；列舉期間被修改會丟 InvalidOperationException，故重試數次。
    /// </summary>
    private string SerializeWithRetry()
    {
        for (int attempt = 0; ; attempt++)
        {
            try { return JsonSerializer.Serialize(this, s_saveOptions); }
            catch (InvalidOperationException) when (attempt < 4) { Thread.Sleep(15); }
        }
    }

    public void ClearRecent()
    {
        lock (_saveLock)
            RecentSources.Clear();
        Save();
    }

    /// <summary>清除所有已記住的 SSH 密碼（全域密碼庫與各設定檔內的密碼）。</summary>
    public void ClearAllSavedSecrets()
    {
        lock (_saveLock)
        {
            SavedSshSecrets.Clear();
            foreach (var p in SshProfiles)
                p.ProtectedPasswordBase64 = "";
        }
        Save();
    }

    public void AddRecent(RecentSourceEntry entry)
    {
        lock (_saveLock)
        {
            RecentSources.RemoveAll(r => r.Kind == entry.Kind && r.TargetOrPath == entry.TargetOrPath && r.Device == entry.Device);
            RecentSources.Insert(0, entry);
            if (RecentSources.Count > 8)
                RecentSources.RemoveRange(8, RecentSources.Count - 8);
        }
        Save();
    }
}
