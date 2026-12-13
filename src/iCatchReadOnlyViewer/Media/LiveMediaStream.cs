namespace iCatchReadOnlyViewer;

// -----------------------------------------------------------------------------
// Channel-backed Stream for LibVLCSharp StreamMediaInput (Prevents Premature EOF)
// -----------------------------------------------------------------------------
public sealed class LiveMediaStream : Stream
{
    private readonly Channel<(long Us, byte[] Data)> _channel = Channel.CreateUnbounded<(long Us, byte[] Data)>(new UnboundedChannelOptions
    {
        SingleReader = true
    });
    private readonly CancellationTokenSource _disposeCts = new();
    private int _disposed;
    private byte[]? _current;
    private int _offset;
    private long _lastReadUs;

    public long LastReadUs => Volatile.Read(ref _lastReadUs);

    public void Enqueue(byte[] data, CancellationToken ct) => Enqueue(0, data, ct);

    public void Enqueue(long us, byte[] data, CancellationToken ct)
    {
        if (ct.IsCancellationRequested || Volatile.Read(ref _disposed) != 0) return;
        _channel.Writer.TryWrite((us, data));
    }

    public void Finish() => _channel.Writer.TryComplete();

    public override int Read(byte[] buffer, int offset, int count)
    {
        while (_current is null || _offset >= _current.Length)
        {
            if (_channel.Reader.TryRead(out var pkt))
            {
                _current = pkt.Data;
                _offset = 0;
                if (pkt.Us > 0)
                    Volatile.Write(ref _lastReadUs, pkt.Us);
                break;
            }
            try
            {
                if (Volatile.Read(ref _disposed) != 0)
                    return 0;
                if (!_channel.Reader.WaitToReadAsync(_disposeCts.Token).AsTask().GetAwaiter().GetResult())
                    return 0;
            }
            catch (OperationCanceledException)
            {
                return 0;
            }
            catch (ChannelClosedException)
            {
                return 0;
            }
            catch (ObjectDisposedException)
            {
                return 0;
            }
        }

        int toCopy = Math.Min(count, _current.Length - _offset);
        Buffer.BlockCopy(_current, _offset, buffer, offset, toCopy);
        _offset += toCopy;
        return toCopy;
    }

    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
    public override void Flush() { }
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    protected override void Dispose(bool disposing)
    {
        if (disposing && Interlocked.Exchange(ref _disposed, 1) == 0)
        {
            _channel.Writer.TryComplete();
            try { _disposeCts.Cancel(); } catch (ObjectDisposedException) { }
            try { _disposeCts.Dispose(); } catch (ObjectDisposedException) { }
        }
        base.Dispose(disposing);
    }
}
