namespace iCatchReadOnlyViewer;

public enum SshAuthMode
{
    Auto = 0,
    PrivateKey = 1,
    Password = 2
}

public sealed class SshProfile
{
    public string Name { get; set; } = "";
    public string Destination { get; set; } = "";
    public SshAuthMode AuthMode { get; set; } = SshAuthMode.Auto;
    public string PrivateKeyPath { get; set; } = "";
    public string ProtectedPasswordBase64 { get; set; } = "";
    public string DevicePath { get; set; } = "";
    public string ExpectedModel { get; set; } = "";

    public override string ToString() => string.IsNullOrWhiteSpace(Name) ? Destination : Name;
}

public static class SshSecretProtector
{
    // 應用程式專屬 entropy：其他程式即使以同一使用者身分呼叫 ProtectedData.Unprotect(…, null, …)
    // 也無法直接解開本程式存放的密文（需知道此 entropy）。
    private static readonly byte[] s_entropy = Encoding.UTF8.GetBytes("iCatchReadOnlyViewer.SshSecret.v2");

    public static string Protect(string? plainText)
    {
        if (string.IsNullOrEmpty(plainText)) return "";
        byte[] bytes = Encoding.UTF8.GetBytes(plainText);
        try
        {
            byte[] protectedBytes = ProtectedData.Protect(bytes, s_entropy, DataProtectionScope.CurrentUser);
            return Convert.ToBase64String(protectedBytes);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
        }
    }

    public static string Unprotect(string? base64) => Unprotect(base64, out _);

    /// <param name="usedLegacyFormat">true 表示密文為舊版（無 entropy）格式，呼叫端應以 <see cref="Protect"/> 重新加密。</param>
    public static string Unprotect(string? base64, out bool usedLegacyFormat)
    {
        usedLegacyFormat = false;
        if (string.IsNullOrWhiteSpace(base64)) return "";
        byte[] protectedBytes;
        try { protectedBytes = Convert.FromBase64String(base64); }
        catch (FormatException) { return ""; }

        try
        {
            return DecodeAndZero(ProtectedData.Unprotect(protectedBytes, s_entropy, DataProtectionScope.CurrentUser));
        }
        catch (CryptographicException) { }

        try
        {
            string plain = DecodeAndZero(ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.CurrentUser));
            usedLegacyFormat = plain.Length > 0;
            return plain;
        }
        catch (CryptographicException)
        {
            return "";
        }
    }

    private static string DecodeAndZero(byte[] bytes)
    {
        try { return Encoding.UTF8.GetString(bytes); }
        finally { CryptographicOperations.ZeroMemory(bytes); }
    }
}
