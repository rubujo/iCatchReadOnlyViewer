using System.Buffers.Binary;
using System.Text;

namespace iCatchReadOnlyViewer.Tests;

/// <summary>建立符合 iCATCH 格式的合成資料，避免測試依賴真實磁碟映像。</summary>
internal static class TestData
{
    public const long Hour = 1_700_002_800L - (1_700_002_800L % 3600); // 2023-11-14 附近的整點

    public static byte[] BuildIndex(long hourUnix, uint ptr, ulong mask = 0x0F, uint? tsOverride = null)
    {
        var data = new byte[1024];
        long days = hourUnix / 86400;
        int hh = (int)(hourUnix % 86400 / 3600);
        int p = 100;
        Encoding.ASCII.GetBytes($"HOUR_{days:D5}:{hh:D2}").CopyTo(data, p);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(p + 38, 4), ptr);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(p + 52, 4), tsOverride ?? (uint)(hourUnix + 5));
        BinaryPrimitives.WriteUInt64LittleEndian(data.AsSpan(p + 56, 8), mask);
        return data;
    }

    /// <summary>建立含單一視訊封包的資料群組（magic 在 offset 0）。</summary>
    public static byte[] BuildGroup(long hourUnix, int camera, int channel, long us, int width = 2560, int height = 1920, int fps = 15, byte nal = 0x40, int payloadLen = 64)
    {
        int padded = payloadLen;
        int size = 44 + padded;
        var d = new byte[288 + size + 16];
        BinaryPrimitives.WriteUInt32LittleEndian(d.AsSpan(0, 4), 0x1234);
        BinaryPrimitives.WriteUInt32LittleEndian(d.AsSpan(12, 4), (uint)(hourUnix + 10));
        BinaryPrimitives.WriteInt32LittleEndian(d.AsSpan(16, 4), 28800);
        BinaryPrimitives.WriteUInt32LittleEndian(d.AsSpan(24, 4), (uint)size);
        BinaryPrimitives.WriteUInt32LittleEndian(d.AsSpan(40, 4), 0xFFFF);
        int h = 288;
        BinaryPrimitives.WriteUInt32LittleEndian(d.AsSpan(h + 4, 4), (uint)camera);
        BinaryPrimitives.WriteUInt32LittleEndian(d.AsSpan(h + 8, 4), (uint)width);
        BinaryPrimitives.WriteUInt32LittleEndian(d.AsSpan(h + 12, 4), (uint)height);
        BinaryPrimitives.WriteUInt32LittleEndian(d.AsSpan(h + 16, 4), (uint)fps);
        BinaryPrimitives.WriteUInt32LittleEndian(d.AsSpan(h + 20, 4), (uint)(us & 0xFFFFFFFF));
        BinaryPrimitives.WriteUInt32LittleEndian(d.AsSpan(h + 24, 4), (uint)(us >> 32));
        BinaryPrimitives.WriteUInt32LittleEndian(d.AsSpan(h + 28, 4), (uint)channel);
        BinaryPrimitives.WriteUInt32LittleEndian(d.AsSpan(h + 36, 4), (uint)payloadLen);
        BinaryPrimitives.WriteUInt32LittleEndian(d.AsSpan(h + 40, 4), (uint)padded);
        int i = 332;
        d[i] = 0; d[i + 1] = 0; d[i + 2] = 0; d[i + 3] = 1; d[i + 4] = nal;
        return d;
    }
}
