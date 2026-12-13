namespace iCatchReadOnlyViewer;

public sealed class SshDiskSource(
    Control owner,
    string destination,
    string device = "",
    string expectedModel = "",
    SshAuthMode authMode = SshAuthMode.Auto,
    string? privateKeyPath = null,
    string? initialPassword = null,
    AppSettings? settings = null) : IDiskSource
{
    private Control _owner = owner;
    private SshClient? _client;
    private string? _trustedFingerprint;
    private string? _runtimePassword = initialPassword;
    private readonly SemaphoreSlim _connectLock = new(1, 1);
    private readonly CancellationTokenSource _disposeCts = new();
    private int _disposedFlag;
    private string _device = device;
    private string _expectedModel = expectedModel;

    public string Destination => destination;
    public string DevicePath => _device;
    public string ExpectedModel => _expectedModel;
    public SshAuthMode AuthMode => authMode;
    public string? PrivateKeyPath => privateKeyPath;
    public string DisplayName => string.IsNullOrWhiteSpace(_expectedModel)
        ? $"SSH: {destination} ({_device})"
        : $"SSH: {_expectedModel} ({_device} @ {destination})";

    public void SetOwner(Control newOwner) => _owner = newOwner;

    public void SetTarget(string newDevice, string newModel)
    {
        _device = newDevice.Trim();
        _expectedModel = newModel.Trim();
    }

    private bool IsOwnerUnavailable() =>
        Volatile.Read(ref _disposedFlag) != 0
        || _owner.IsDisposed
        || _owner.Disposing
        || !_owner.IsHandleCreated
        || (_owner is MainForm mf && mf.IsClosing);

    public async Task<List<RemoteDiskInfo>> ListDisksAsync(CancellationToken ct)
    {
        var client = await GetClientAsync(ct);
        using var cmd = client.CreateCommand("lsblk -J -d -b -o NAME,SIZE,RO,MODEL,SERIAL 2>/dev/null || lsblk -J -d -b -o NAME,SIZE,RO,MODEL");
        cmd.CommandTimeout = TimeSpan.FromSeconds(30); // 避免遠端 lsblk 卡住時永遠等待
        var asyncResult = cmd.BeginExecute();
        using var reg = ct.Register(() => { try { cmd.CancelAsync(); } catch { } });
        string json = await Task.Run(() => cmd.EndExecute(asyncResult), CancellationToken.None);
        ct.ThrowIfCancellationRequested();
        if (cmd.ExitStatus != 0 || string.IsNullOrWhiteSpace(json))
            throw new IOException(Loc.F(Strings.Ssh_ListFailed, cmd.ExitStatus, cmd.Error.Trim()));

        var list = new List<RemoteDiskInfo>();
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("blockdevices", out var devs) || devs.ValueKind != JsonValueKind.Array)
                return list;
            foreach (var el in devs.EnumerateArray())
            {
                if (el.ValueKind != JsonValueKind.Object) continue;
                string name = el.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String ? n.GetString() ?? "" : "";
                if (string.IsNullOrWhiteSpace(name)) continue;
                long size = 0;
                if (el.TryGetProperty("size", out var s))
                    size = s.ValueKind == JsonValueKind.Number && s.TryGetInt64(out long ns) ? ns
                         : s.ValueKind == JsonValueKind.String && long.TryParse(s.GetString(), out long ps) ? ps : 0;
                bool ro = false;
                if (el.TryGetProperty("ro", out var r))
                    ro = r.ValueKind == JsonValueKind.True
                      || (r.ValueKind == JsonValueKind.Number && r.TryGetInt32(out int ri) && ri == 1)
                      || (r.ValueKind == JsonValueKind.String && r.GetString() is "1" or "true" or "True");
                string model = el.TryGetProperty("model", out var m) && m.ValueKind == JsonValueKind.String ? (m.GetString() ?? "").Trim() : "";
                string serial = el.TryGetProperty("serial", out var sn) && sn.ValueKind == JsonValueKind.String ? (sn.GetString() ?? "").Trim() : "";
                list.Add(new RemoteDiskInfo($"/dev/{name}", size, ro, model, serial));
            }
        }
        catch (JsonException ex)
        {
            throw new IOException(Loc.F(Strings.Ssh_LsblkParseFailed, ex.Message), ex);
        }
        return list;
    }

    public async Task SetDeviceReadOnlyAsync(string devicePath, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(devicePath) || !devicePath.StartsWith("/dev/", StringComparison.Ordinal))
            throw new ArgumentException(Loc.F(Strings.Ssh_InvalidDevicePath, devicePath), nameof(devicePath));

        var client = await GetClientAsync(ct);
        string escaped = devicePath.Replace("'", "'\\''");
        string cmdText = $"(blockdev --setro '{escaped}' 2>/dev/null || sudo -n blockdev --setro '{escaped}') && test \"$(blockdev --getro '{escaped}')\" = \"1\"";
        using var cmd = client.CreateCommand(cmdText);
        var asyncResult = cmd.BeginExecute();
        using var reg = ct.Register(() => { try { cmd.CancelAsync(); } catch { } });
        await Task.Run(() => cmd.EndExecute(asyncResult), CancellationToken.None);
        ct.ThrowIfCancellationRequested();
        if (cmd.ExitStatus != 0)
            throw new IOException(Loc.F(Strings.Ssh_SetRoFailed, cmd.ExitStatus, cmd.Error.Trim()));
    }

    public async Task<byte[]> ReadIndexAsync(CancellationToken ct)
    {
        using var ms = new MemoryStream(ICatchParser.DataBase);
        await RunRemoteAsync("index", 0, ICatchParser.DataBase, async (buf, len) =>
        {
            await ms.WriteAsync(buf.AsMemory(0, len), ct);
        }, ct);
        return ms.ToArray();
    }

    public Task StreamRangeAsync(long start, long stop, Func<byte[], int, Task> onChunk, CancellationToken ct)
        => RunRemoteAsync("read", start, stop, onChunk, ct);

    public static (string Host, int Port, string User) ParseTarget(string raw)
    {
        string s = raw.Trim();
        if (s.StartsWith("ssh://", StringComparison.OrdinalIgnoreCase))
            s = s[6..];

        string user = "root";
        int at = s.LastIndexOf('@');
        if (at >= 0)
        {
            user = s[..at].Trim();
            if (user.Length == 0) user = "root";
            s = s[(at + 1)..];
        }

        string host = s;
        int port = 22;
        if (s.StartsWith('['))
        {
            int endBracket = s.IndexOf(']');
            if (endBracket > 0)
            {
                host = s[1..endBracket];
                if (endBracket + 2 <= s.Length && s[endBracket + 1] == ':' && int.TryParse(s[(endBracket + 2)..], out int p) && p is >= 1 and <= 65535)
                    port = p;
                return (host, port, user);
            }
        }
        int colon = s.LastIndexOf(':');
        if (colon > 0 && s.IndexOf(':') == colon && int.TryParse(s[(colon + 1)..], out int parsedPort) && parsedPort is >= 1 and <= 65535)
        {
            host = s[..colon];
            port = parsedPort;
        }
        return (host, port, user);
    }

    private (string? Secret, bool Remember) PromptSecret(string title, string prompt, bool mask = true, bool allowRemember = false)
    {
        if (IsOwnerUnavailable())
            throw new OperationCanceledException(Strings.Ssh_AuthCancelledWindowClosed);
        string? result = null;
        bool remember = false;
        bool aborted = false;
        try
        {
            _owner.Invoke(() =>
            {
                if (IsOwnerUnavailable())
                {
                    aborted = true;
                    return;
                }
                using var dlg = new SecretPromptDialog(title, prompt, mask, allowRemember);
                if (dlg.ShowDialog(_owner) == DialogResult.OK)
                {
                    result = dlg.Secret;
                    remember = dlg.Remember;
                }
            });
        }
        catch (ObjectDisposedException) { aborted = true; }
        catch (InvalidOperationException) { aborted = true; }
        if (aborted)
            throw new OperationCanceledException(Strings.Ssh_AuthCancelledWindowClosed);
        return (result, remember);
    }

    private PrivateKeyFile? TryLoadPrivateKey(string keyPath, string label, bool required)
    {
        if (!File.Exists(keyPath))
        {
            if (required) throw new FileNotFoundException(Loc.F(Strings.Ssh_KeyFileNotFound, keyPath), keyPath);
            return null;
        }

        try
        {
            return new PrivateKeyFile(keyPath);
        }
        catch (SshPassPhraseNullOrEmptyException)
        {
            if (!string.IsNullOrEmpty(_runtimePassword))
            {
                try { return new PrivateKeyFile(keyPath, _runtimePassword); }
                catch (Exception ex) when (ex is SshPassPhraseNullOrEmptyException or SshException) { }
            }
            string? pass = PromptSecret(Strings.Ssh_KeyPassphraseTitle, Loc.F(Strings.Ssh_KeyPassphrasePrompt, label)).Secret;
            if (pass is null)
            {
                if (required) throw new OperationCanceledException(Strings.Ssh_KeyPassphraseCancelled);
                return null;
            }
            return new PrivateKeyFile(keyPath, pass);
        }
        catch (Exception ex) when (!required && ex is not OperationCanceledException)
        {
            return null;
        }
    }

    private async Task<SshClient> GetClientAsync(CancellationToken ct)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposedFlag) != 0, this);
        CancellationTokenSource linkedCts;
        try
        {
            linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, _disposeCts.Token);
        }
        catch (ObjectDisposedException)
        {
            throw new ObjectDisposedException(nameof(SshDiskSource));
        }
        using var _ = linkedCts;
        var effectiveCt = linkedCts.Token;
        try
        {
            await _connectLock.WaitAsync(effectiveCt);
        }
        catch (ObjectDisposedException)
        {
            throw new ObjectDisposedException(nameof(SshDiskSource));
        }
        try
        {
            ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposedFlag) != 0, this);
            if (_client is { IsConnected: true })
                return _client;

            _client?.Dispose();
            _client = null;

            var (host, port, user) = ParseTarget(destination);
            if (string.IsNullOrWhiteSpace(host))
                throw new ArgumentException(Strings.Ssh_HostRequired, nameof(destination));
            var auths = new List<AuthenticationMethod>();

            if (string.IsNullOrEmpty(_runtimePassword) && settings?.GetSavedSshSecret(destination) is { Length: > 0 } savedPwd)
                _runtimePassword = savedPwd;

            string? pendingPwdToRemember = null;
            bool userCancelledPrompt = false;
            var kbd = new KeyboardInteractiveAuthenticationMethod(user);
            kbd.AuthenticationPrompt += (_, e) =>
            {
                foreach (var p in e.Prompts)
                {
                    try
                    {
                        var (resp, _) = PromptSecret(Loc.F(Strings.Ssh_AuthTitle, user, host), p.Request, p.IsEchoed == false);
                        if (resp is null)
                        {
                            userCancelledPrompt = true;
                            p.Response = string.Empty;
                            return;
                        }
                        p.Response = resp;
                    }
                    catch (OperationCanceledException)
                    {
                        userCancelledPrompt = true;
                        p.Response = string.Empty;
                        return;
                    }
                }
            };

            string? explicitKey = string.IsNullOrWhiteSpace(privateKeyPath) ? null : privateKeyPath.Trim();

            switch (authMode)
            {
                case SshAuthMode.PrivateKey:
                {
                    if (string.IsNullOrWhiteSpace(explicitKey))
                        throw new InvalidOperationException(Strings.Ssh_KeyPathRequired);
                    var keyFile = TryLoadPrivateKey(explicitKey, Path.GetFileName(explicitKey), required: true)!;
                    auths.Add(new PrivateKeyAuthenticationMethod(user, keyFile));
                    break;
                }
                case SshAuthMode.Password:
                {
                    string? pwd = _runtimePassword;
                    if (string.IsNullOrEmpty(pwd))
                    {
                        var (entered, rem) = PromptSecret(Strings.Ssh_PasswordLoginTitle, Loc.F(Strings.Ssh_PasswordPrompt, user, host, port), allowRemember: true);
                        pwd = entered;
                        if (rem && !string.IsNullOrEmpty(entered)) pendingPwdToRemember = entered;
                    }
                    if (pwd is null) throw new OperationCanceledException(Strings.Ssh_LoginCancelled);
                    _runtimePassword = pwd;
                    auths.Add(new PasswordAuthenticationMethod(user, pwd));
                    auths.Add(kbd);
                    break;
                }
                default: // SshAuthMode.Auto
                {
                    if (!string.IsNullOrEmpty(explicitKey))
                    {
                        var keyFile = TryLoadPrivateKey(explicitKey, Path.GetFileName(explicitKey), required: false);
                        if (keyFile is not null)
                            auths.Add(new PrivateKeyAuthenticationMethod(user, keyFile));
                    }

                    string sshDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".ssh");
                    foreach (var keyName in new[] { "id_ed25519", "id_rsa", "id_ecdsa" })
                    {
                        string keyPath = Path.Combine(sshDir, keyName);
                        if (!string.IsNullOrEmpty(explicitKey) &&
                            string.Equals(Path.GetFullPath(keyPath), Path.GetFullPath(explicitKey), StringComparison.OrdinalIgnoreCase))
                            continue;
                        var keyFile = TryLoadPrivateKey(keyPath, keyName, required: false);
                        if (keyFile is not null)
                            auths.Add(new PrivateKeyAuthenticationMethod(user, keyFile));
                    }

                    bool hasAnyKey = auths.Count > 0;
                    auths.Add(kbd);

                    if (!hasAnyKey)
                    {
                        string? pwd = _runtimePassword;
                        if (string.IsNullOrEmpty(pwd))
                        {
                            var (entered, rem) = PromptSecret(Strings.Ssh_PasswordLoginTitle, Loc.F(Strings.Ssh_PasswordPrompt, user, host, port), allowRemember: true);
                            pwd = entered;
                            if (rem && !string.IsNullOrEmpty(entered)) pendingPwdToRemember = entered;
                        }
                        if (pwd is null) throw new OperationCanceledException(Strings.Ssh_LoginCancelled);
                        _runtimePassword = pwd;
                        auths.Insert(0, new PasswordAuthenticationMethod(user, pwd));
                    }
                    else if (!string.IsNullOrEmpty(_runtimePassword))
                    {
                        auths.Add(new PasswordAuthenticationMethod(user, _runtimePassword));
                    }
                    break;
                }
            }

            var connInfo = new ConnectionInfo(host, port, user, [.. auths]) { Timeout = TimeSpan.FromSeconds(10) };
            SshClient? client = new SshClient(connInfo);
            try
            {
                client.HostKeyReceived += (_, e) =>
                {
                    string fp = "SHA256:" + Convert.ToBase64String(SHA256.HashData(e.HostKey)).TrimEnd('=');
                    if (_trustedFingerprint == fp) { e.CanTrust = true; return; }

                    string? known = settings?.GetKnownHostFingerprint(host, port, e.HostKeyName);
                    if (known is not null && string.Equals(known, fp, StringComparison.Ordinal))
                    {
                        _trustedFingerprint = fp;
                        e.CanTrust = true;
                        return;
                    }
                    if (IsOwnerUnavailable())
                    {
                        userCancelledPrompt = true;
                        e.CanTrust = false;
                        return;
                    }

                    bool changed = known is not null;
                    string message = changed
                        ? Loc.F(Strings.Ssh_HostKeyChanged, host, port, e.HostKeyName, known, fp)
                        : Loc.F(Strings.Ssh_HostKeyNew, host, port, e.HostKeyName, fp);
                    bool ok = false;
                    try
                    {
                        _owner.Invoke(() =>
                        {
                            if (IsOwnerUnavailable())
                                return;
                            ok = MessageBox.Show(_owner, message, changed ? Strings.Ssh_HostKeyChangedTitle : Strings.Ssh_HostKeyConfirmTitle,
                                MessageBoxButtons.YesNo, changed ? MessageBoxIcon.Warning : MessageBoxIcon.Question,
                                changed ? MessageBoxDefaultButton.Button2 : MessageBoxDefaultButton.Button1) == DialogResult.Yes;
                        });
                    }
                    catch (ObjectDisposedException) { }
                    catch (InvalidOperationException) { }
                    if (ok)
                    {
                        _trustedFingerprint = fp;
                        settings?.SetKnownHostFingerprint(host, port, e.HostKeyName, fp);
                    }
                    else userCancelledPrompt = true;
                    e.CanTrust = ok;
                };

                try
                {
                    await client.ConnectAsync(effectiveCt);
                    if (userCancelledPrompt)
                    {
                        throw new OperationCanceledException(Strings.Ssh_LoginCancelled);
                    }
                }
                catch (SshAuthenticationException) when (authMode != SshAuthMode.PrivateKey && !userCancelledPrompt)
                {
                    client.Dispose();
                    client = null;
                    string promptMsg = authMode == SshAuthMode.Password
                        ? Loc.F(Strings.Ssh_PasswordRetryPrompt, user, host, port)
                        : Loc.F(Strings.Ssh_KeyRejectedPrompt, user, host, port);
                    var (pwd, rem) = PromptSecret(Strings.Ssh_PasswordLoginTitle, promptMsg, allowRemember: true);
                    if (pwd is null) throw new OperationCanceledException(Strings.Ssh_LoginCancelled);
                    var pwdInfo = new ConnectionInfo(host, port, user, new PasswordAuthenticationMethod(user, pwd), kbd)
                    {
                        Timeout = TimeSpan.FromSeconds(10)
                    };
                    client = new SshClient(pwdInfo);
                    client.HostKeyReceived += (_, e) =>
                    {
                        string fp = "SHA256:" + Convert.ToBase64String(SHA256.HashData(e.HostKey)).TrimEnd('=');
                        e.CanTrust = _trustedFingerprint == fp;
                    };
                    await client.ConnectAsync(effectiveCt);
                    _runtimePassword = pwd;
                    if (rem && !string.IsNullOrEmpty(pwd))
                        pendingPwdToRemember = pwd;
                }
                catch (SshAuthenticationException) when (userCancelledPrompt)
                {
                    throw new OperationCanceledException(Strings.Ssh_LoginCancelled);
                }
                catch (SshConnectionException) when (userCancelledPrompt)
                {
                    throw new OperationCanceledException(Strings.Ssh_HostTrustCancelled);
                }

                if (pendingPwdToRemember is not null)
                    settings?.SetSavedSshSecret(destination, pendingPwdToRemember);

                ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposedFlag) != 0, this);
                _client = client;
                client = null;
                return _client;
            }
            finally
            {
                client?.Dispose();
            }
        }
        finally
        {
            try { _connectLock.Release(); }
            catch (ObjectDisposedException) { }
        }
    }

    private async Task RunRemoteAsync(string mode, long start, long stop, Func<byte[], int, Task> onChunk, CancellationToken ct)
    {
        const string remotePy = """
            import signal, subprocess, sys
            signal.signal(signal.SIGPIPE, signal.SIG_DFL)
            mode, dev, model, s0, s1 = sys.argv[2], sys.argv[3], sys.argv[4], int(sys.argv[5]), int(sys.argv[6])
            st = subprocess.check_output(["lsblk", "-dno", "MODEL,RO", dev], text=True).strip().split()
            if (model and st != [*model.split(), "1"]) or (not model and (not st or st[-1] != "1")):
                raise RuntimeError(f"Expected read-only {model or '(any)'} at {dev}; got {st!r}")
            with open(dev, "rb", buffering=0) as f:
                f.seek(0, 2)
                size = f.tell()
                pos = max(0, min(s0, size))
                end = max(pos, min(s1, size))
                f.seek(pos)
                rem = end - pos
                while rem > 0:
                    buf = f.read(min(1048576, rem))
                    if not buf:
                        break
                    sys.stdout.buffer.write(buf)
                    rem -= len(buf)
            sys.stdout.buffer.flush()
            """;

        var client = await GetClientAsync(ct);
        string b64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(remotePy));
        string escapedDevice = _device.Replace("'", "'\\''");
        string escapedModel = _expectedModel.Replace("'", "'\\''");
        string cmdText = $"python3 -u -c \"import base64,sys; exec(base64.b64decode(sys.argv[1]))\" {b64} {mode} '{escapedDevice}' '{escapedModel}' {start} {stop}";

        using var cmd = client.CreateCommand(cmdText);
        var asyncResult = cmd.BeginExecute();
        using var reg = ct.Register(() => { try { cmd.CancelAsync(); } catch { } });

        var buffer = new byte[1024 * 1024];
        while (true)
        {
            ct.ThrowIfCancellationRequested();
            int read = await cmd.OutputStream.ReadAsync(buffer, 0, buffer.Length, ct).WaitAsync(ct);
            if (read == 0) break;
            await onChunk(buffer, read);
        }
        ct.ThrowIfCancellationRequested();
        await Task.Run(() => cmd.EndExecute(asyncResult), CancellationToken.None);
        ct.ThrowIfCancellationRequested();

        if (cmd.ExitStatus != 0)
            throw new IOException(Loc.F(Strings.Ssh_ReadFailed, cmd.ExitStatus, cmd.Error.Trim()));
    }

    public async Task<List<HourEntry>> ScanGapAsync(long startOffset, long stopOffset, Action<int, int> onProgress, CancellationToken ct, bool fullScan = false)
    {
        const string gapPy = """
            import re, signal, struct, subprocess, sys
            signal.signal(signal.SIGPIPE, signal.SIG_DFL)
            dev, model, s0, s1, full = sys.argv[2], sys.argv[3], int(sys.argv[4]), int(sys.argv[5]), sys.argv[6] == "1"
            st = subprocess.check_output(["lsblk", "-dno", "MODEL,RO", dev], text=True).strip().split()
            if (model and st != [*model.split(), "1"]) or (not model and (not st or st[-1] != "1")):
                raise RuntimeError(f"Expected read-only {model or '(any)'} at {dev}; got {st!r}")
            magic = re.compile(b"\x34\x12\x00\x00")
            hours = {}
            step = 16 * 1048576
            sample = (18 * 1048576) if full else (2 * 1048576)
            with open(dev, "rb", buffering=0) as f:
                size = f.seek(0, 2)
                start = max(0 if full else 16 * 1048576, s0)
                stop = min(size, s1) if s1 > 0 else size
                total = max(1, stop - start)
                last_pct = -1
                for idx, pos in enumerate(range(start, stop, step)):
                    f.seek(pos)
                    d = f.read(min(sample, stop - pos))
                    owned = min(step, len(d)) if full else len(d)
                    cursor = 0
                    while True:
                        hit = magic.search(d, cursor, owned)
                        if hit is None:
                            break
                        p = hit.start()
                        if p + 337 > len(d):
                            break
                        ts, tz, _, sz = struct.unpack_from("<IiII", d, p + 12)
                        if 1500000000 <= ts <= 2100000000 and tz % 900 == 0 and -43200 <= tz <= 50400 and 332 <= 288 + sz <= len(d) - p:
                            h = ts - (ts % 3600)
                            abs_s = pos + p
                            abs_e = abs_s + 288 + sz
                            if h not in hours:
                                hours[h] = [abs_s, abs_e]
                                print(f"H {h} {abs_s}", flush=True)
                            else:
                                if abs_s < hours[h][0]: hours[h][0] = abs_s
                                if abs_e > hours[h][1]: hours[h][1] = abs_e
                            if not full:
                                break
                            cursor = p + 288 + sz
                        else:
                            cursor = p + 4
                    pct = (pos - start) * 100 // total
                    if pct > last_pct:
                        last_pct = pct
                        print(f"P {pct} {len(hours)}", flush=True)
                    elif (idx & 63) == 63:
                        print("K", flush=True)
            for h, (s_off, e_off) in sorted(hours.items()):
                print(f"R {h} {s_off} {e_off}", flush=True)
            """;

        var client = await GetClientAsync(ct);
        string b64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(gapPy));
        string escapedDevice = _device.Replace("'", "'\\''");
        string escapedModel = _expectedModel.Replace("'", "'\\''");
        string fullFlag = fullScan ? "1" : "0";
        string cmdText = $"python3 -u -c \"import base64,sys; exec(base64.b64decode(sys.argv[1]))\" {b64} '{escapedDevice}' '{escapedModel}' {startOffset} {stopOffset} {fullFlag}";

        var byHour = new Dictionary<long, HourEntry>();
        using var cmd = client.CreateCommand(cmdText);
        var asyncResult = cmd.BeginExecute();
        using var reg = ct.Register(() => { try { cmd.CancelAsync(); } catch { } });

        using (var reader = new StreamReader(cmd.OutputStream, Encoding.ASCII, leaveOpen: true))
        {
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                string? line = await reader.ReadLineAsync(ct).AsTask().WaitAsync(ct);
                if (line is null) break;
                if (line.StartsWith("R "))
                {
                    var parts = line.Split(' ');
                    if (parts.Length == 4 && long.TryParse(parts[1], out long h) && long.TryParse(parts[2], out long sOff) && long.TryParse(parts[3], out long eOff))
                    {
                        var dt = DateTimeOffset.FromUnixTimeSeconds(h).ToOffset(ICatchParser.TaipeiOffset);
                        byHour[h] = new HourEntry(h, dt, sOff, 0, -1, eOff);
                    }
                }
                else if (line.StartsWith("H "))
                {
                    var parts = line.Split(' ');
                    if (parts.Length == 3 && long.TryParse(parts[1], out long h) && long.TryParse(parts[2], out long pos) && !byHour.ContainsKey(h))
                    {
                        var dt = DateTimeOffset.FromUnixTimeSeconds(h).ToOffset(ICatchParser.TaipeiOffset);
                        byHour[h] = new HourEntry(h, dt, pos, 0, -1);
                    }
                }
                else if (line.StartsWith("P "))
                {
                    var parts = line.Split(' ');
                    if (parts.Length == 3 && int.TryParse(parts[1], out int pct) && int.TryParse(parts[2], out int cnt))
                        onProgress(pct, cnt);
                }
            }
        }
        ct.ThrowIfCancellationRequested();
        await Task.Run(() => cmd.EndExecute(asyncResult), CancellationToken.None);
        ct.ThrowIfCancellationRequested();

        if (cmd.ExitStatus != 0)
            throw new IOException(Loc.F(Strings.Ssh_ScanFailed, cmd.ExitStatus, cmd.Error.Trim()));
        return [.. byHour.Values.OrderBy(e => e.HourUnix)];
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposedFlag, 1) != 0) return;
        try { _disposeCts.Cancel(); } catch { }
        bool acquired = false;
        try
        {
            acquired = _connectLock.Wait(0);
            if (acquired)
            {
                if (_client is { IsConnected: true }) _client.Disconnect();
                _client?.Dispose();
                _client = null;
            }
        }
        catch { }
        finally
        {
            if (acquired)
            {
                try { _connectLock.Release(); } catch (ObjectDisposedException) { }
            }
        }
        try { _disposeCts.Dispose(); } catch { }
    }
}
