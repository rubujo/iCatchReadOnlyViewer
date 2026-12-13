using System.Security.Cryptography;

namespace iCatchReadOnlyViewer.Tests;

public class SshTargetTests
{
    [Theory]
    [InlineData("192.168.1.10", "192.168.1.10", 22, "root")]
    [InlineData("admin@nas:2222", "nas", 2222, "admin")]
    [InlineData("ssh://u@host", "host", 22, "u")]
    [InlineData("u@[fe80::1]:2200", "fe80::1", 2200, "u")]
    [InlineData("u@host:99999", "host:99999", 22, "u")]   // 超出範圍的連接埠不採用
    public void ParseTarget_Works(string raw, string host, int port, string user)
        => Assert.Equal((host, port, user), SshDiskSource.ParseTarget(raw));
}

public class SecretProtectorTests
{
    [Fact]
    public void RoundTrip_Works_AndIsNotPlaintext()
    {
        string enc = SshSecretProtector.Protect("p@ss 密碼");
        Assert.DoesNotContain("p@ss", enc);
        Assert.Equal("p@ss 密碼", SshSecretProtector.Unprotect(enc, out bool legacy));
        Assert.False(legacy);
    }

    [Fact]
    public void LegacyCiphertext_IsReadable_AndFlagged()
    {
        byte[] legacyBytes = ProtectedData.Protect("old"u8.ToArray(), null, DataProtectionScope.CurrentUser);
        string plain = SshSecretProtector.Unprotect(Convert.ToBase64String(legacyBytes), out bool legacy);
        Assert.Equal("old", plain);
        Assert.True(legacy);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-base64!!")]
    [InlineData("AAAA")]
    public void InvalidInput_ReturnsEmpty(string input)
        => Assert.Equal("", SshSecretProtector.Unprotect(input));
}

public class AppSettingsTests
{
    [Fact]
    public void NormalizeSshSecretKey_UsesUserHostPort()
        => Assert.Equal("root@nas:22", AppSettings.NormalizeSshSecretKey("nas"));
}

public class WindowsDiskPathTests
{
    [Theory]
    [InlineData(@"\\.\PHYSICALDRIVE0")]
    [InlineData(@"\\.\physicaldrive12")]
    public void ValidPaths_AreAccepted(string path)
        => Assert.Equal(path, new WindowsPhysicalDiskSource(path, "m", 1024).DevicePath);

    [Theory]
    [InlineData(@"C:\secret.txt")]
    [InlineData(@"\\.\C:")]
    [InlineData(@"\\.\PHYSICALDRIVE0\..\..\x")]
    [InlineData("")]
    public void InvalidPaths_AreRejected(string path)
        => Assert.Throws<ArgumentException>(() => new WindowsPhysicalDiskSource(path, "m", 1024));
}
