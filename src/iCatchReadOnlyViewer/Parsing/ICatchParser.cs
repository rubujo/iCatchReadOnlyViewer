namespace iCatchReadOnlyViewer;

// -----------------------------------------------------------------------------
// iCATCH Binary Index & Frame Parser
// -----------------------------------------------------------------------------
public static partial class ICatchParser
{
    public const int MiB = 1024 * 1024;
    public const int DataBase = 16 * MiB;
    public static readonly TimeSpan TaipeiOffset = TimeSpan.FromHours(8);
    private static readonly byte[] Magic = [0x34, 0x12, 0x00, 0x00];
    private static readonly int[] AacRates = [96000, 88200, 64000, 48000, 44100, 32000, 24000, 22050, 16000, 12000, 11025, 8000, 7350];

    public static bool IsSpsNal(VideoCodec codec, byte nalType) =>
        IsKeyFrameNal(codec, nalType);

    public static bool IsKeyFrameNal(VideoCodec codec, byte nalType) => codec == VideoCodec.Hevc
        ? ((nalType >> 1) & 0x3F) is 32 or 33 or 19 or 20 or 21 or 16 or 17 or 18 // VPS, SPS, IDR_W_RADL, IDR_N_LP, CRA_NUT, BLA
        : (nalType & 0x1F) is 7 or 5;                                             // SPS, IDR

    public static bool IsTrickPlayNal(VideoCodec codec, byte nalType) => codec == VideoCodec.Hevc
        ? ((nalType >> 1) & 0x3F) is 32 or 33 or 34 or 19 or 20 or 21 or 16 or 17 or 18 // VPS, SPS, PPS, IDR_W_RADL, IDR_N_LP, CRA_NUT, BLA
        : (nalType & 0x1F) is 7 or 8 or 5;                                               // SPS, PPS, IDR

    private static readonly Func<VideoCodec, byte, bool> KeyFrameNalPredicate = IsKeyFrameNal;
    private static readonly Func<VideoCodec, byte, bool> TrickPlayNalPredicate = IsTrickPlayNal;

    public static bool PayloadContainsNal(VideoCodec codec, ReadOnlySpan<byte> payload, Func<VideoCodec, byte, bool> predicate)
    {
        int len = payload.Length;
        int i = 0;
        while (i + 3 < len)
        {
            if (payload[i] == 0 && payload[i + 1] == 0)
            {
                if (payload[i + 2] == 1)
                {
                    if (predicate(codec, payload[i + 3]))
                        return true;
                    i += 4;
                    continue;
                }
                if (i + 4 < len && payload[i + 2] == 0 && payload[i + 3] == 1)
                {
                    if (predicate(codec, payload[i + 4]))
                        return true;
                    i += 5;
                    continue;
                }
            }
            i++;
        }
        return false;
    }

    public static bool IsKeyFramePacket(VideoPacket p) =>
        IsKeyFrameNal(p.Codec, p.NalType) || PayloadContainsNal(p.Codec, p.Payload, KeyFrameNalPredicate);

    public static bool IsTrickPlayPacket(VideoPacket p) =>
        IsTrickPlayNal(p.Codec, p.NalType) || PayloadContainsNal(p.Codec, p.Payload, TrickPlayNalPredicate);

    [GeneratedRegex(@"HOUR_([0-9]{5}):([0-9]{2})", RegexOptions.Compiled)]
    private static partial Regex HourRegex();

    public static void ScanChunkHours(ReadOnlySpan<byte> data, long baseOffset, int ownedBytes, Dictionary<long, (long MinStart, long MaxEnd)> hours)
    {
        int limit = Math.Min(ownedBytes, data.Length);
        int searchPos = 0;
        while (searchPos < limit)
        {
            int hit = data[searchPos..limit].IndexOf(Magic);
            if (hit < 0) break;
            int p = searchPos + hit;
            if (p + 337 > data.Length) break;

            uint ts = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(p + 12, 4));
            int tz = BinaryPrimitives.ReadInt32LittleEndian(data.Slice(p + 16, 4));
            uint sz = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(p + 24, 4));
            if (ts >= 1_500_000_000U && ts <= 2_100_000_000U && tz % 900 == 0 && tz >= -43200 && tz <= 50400 && 332 <= 288L + sz && 288L + sz <= data.Length - p)
            {
                long h = ts - (ts % 3600L);
                long absStart = baseOffset + p;
                long absEnd = absStart + 288L + sz;
                if (hours.TryGetValue(h, out var cur))
                    hours[h] = (Math.Min(cur.MinStart, absStart), Math.Max(cur.MaxEnd, absEnd));
                else
                    hours[h] = (absStart, absEnd);
                searchPos = p + 288 + (int)sz;
            }
            else
            {
                searchPos = p + 4;
            }
        }
    }

    public static bool TryReadFirstGroupHour(ReadOnlySpan<byte> data, out long hourUnix)
    {
        int searchPos = 0;
        while (searchPos < data.Length)
        {
            int hit = data[searchPos..].IndexOf(Magic);
            if (hit < 0) break;
            int p = searchPos + hit;
            searchPos = p + 4;
            if (p + 337 > data.Length) break;

            uint ts = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(p + 12, 4));
            int tz = BinaryPrimitives.ReadInt32LittleEndian(data.Slice(p + 16, 4));
            uint sz = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(p + 24, 4));
            // 與 ScanChunkHours／遠端 Python 掃描一致：時間戳需在合理範圍，避免隨機位元組誤判成「未來」的小時。
            if (ts >= 1_500_000_000U && ts <= 2_100_000_000U && tz % 900 == 0 && tz >= -43200 && tz <= 50400 && 332 <= 288L + sz && 288L + sz <= data.Length - p)
            {
                hourUnix = ts - (ts % 3600L);
                return true;
            }
        }
        hourUnix = 0;
        return false;
    }

    public static IndexReport ParseIndexDetailed(byte[] data)
    {
        string ascii = Encoding.ASCII.GetString(data);
        var hours = new SortedDictionary<long, HourEntry>();
        var anomalies = new List<IndexAnomaly>();
        int total = 0;

        foreach (Match m in HourRegex().Matches(ascii))
        {
            total++;
            int p = m.Index;
            if (p + 68 > data.Length) continue;
            int hh = int.Parse(m.Groups[2].ValueSpan);
            if (hh >= 24) continue;

            long days = long.Parse(m.Groups[1].ValueSpan);
            long hour = days * 86400L + hh * 3600L;
            var dt = DateTimeOffset.FromUnixTimeSeconds(hour).ToOffset(TaipeiOffset);

            uint ts = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(p + 52, 4));
            ulong mask = BinaryPrimitives.ReadUInt64LittleEndian(data.AsSpan(p + 56, 8));
            uint ptr = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(p + 38, 4));
            long offset = DataBase + (long)ptr * 65536L;

            if (ts < hour || ts >= hour + 3600)
            {
                anomalies.Add(new IndexAnomaly(p, m.Value, dt, ts, mask, offset, "ts_out_of_hour"));
                continue;
            }
            if (mask == 0 || mask >= (1UL << 60))
            {
                anomalies.Add(new IndexAnomaly(p, m.Value, dt, ts, mask, offset, "invalid_minute_mask"));
                continue;
            }
            if (hours.TryGetValue(hour, out var existing) && existing.Offset != offset)
            {
                anomalies.Add(new IndexAnomaly(p, m.Value, dt, ts, mask, offset, $"conflicting_offset (kept {existing.Offset})"));
                continue;
            }
            hours[hour] = new HourEntry(hour, dt, offset, mask, p);
        }
        return new IndexReport(hours, anomalies, total);
    }

    public static void ParseWindow(ReadOnlySpan<byte> data, int ownedBytes, long hourUnix, Action<ParsedRecord> emit)
    {
        int searchPos = 0;
        groupLoop:
        while (searchPos < ownedBytes)
        {
            int hit = data[searchPos..].IndexOf(Magic);
            if (hit < 0) break groupLoop;
            int p = searchPos + hit;
            searchPos = p + 4;

            if (p >= ownedBytes || p + 337 > data.Length)
                break groupLoop;

            uint ts = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(p + 12, 4));
            int tz = BinaryPrimitives.ReadInt32LittleEndian(data.Slice(p + 16, 4));
            uint size = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(p + 24, 4));

            long iLong = p + 332L;
            long endLong = p + 288L + size;
            if (ts < hourUnix - 60 || ts >= hourUnix + 3660 || tz % 900 != 0 || tz < -43200 || tz > 50400)
                continue groupLoop;
            if (iLong + 5 > endLong || endLong > data.Length)
                continue groupLoop;

            int i = (int)iLong;
            int end = (int)endLong;
            uint mask = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(p + 40, 4));

            while (i + 5 <= end)
            {
                var header = data.Slice(i - 44, 44);
                uint camera = BinaryPrimitives.ReadUInt32LittleEndian(header.Slice(4, 4));
                uint width = BinaryPrimitives.ReadUInt32LittleEndian(header.Slice(8, 4));
                uint height = BinaryPrimitives.ReadUInt32LittleEndian(header.Slice(12, 4));
                uint fps = BinaryPrimitives.ReadUInt32LittleEndian(header.Slice(16, 4));
                uint usLo = BinaryPrimitives.ReadUInt32LittleEndian(header.Slice(20, 4));
                uint usHi = BinaryPrimitives.ReadUInt32LittleEndian(header.Slice(24, 4));
                uint channel = BinaryPrimitives.ReadUInt32LittleEndian(header.Slice(28, 4));
                uint length = BinaryPrimitives.ReadUInt32LittleEndian(header.Slice(36, 4));
                uint padded = BinaryPrimitives.ReadUInt32LittleEndian(header.Slice(40, 4));

                if (length == 0 || length > padded || padded > length + 3 || i + (long)padded > end)
                    break;

                long us = ((long)usHi << 32) | usLo;
                long sec = us / 1_000_000L;
                int len = (int)length;

                bool hasStart = data[i] == 0 && data[i + 1] == 0 && data[i + 2] == 0 && data[i + 3] == 1;
                bool isVideo = (channel == 2 || channel == 3)
                    && len >= 6
                    && hasStart
                    && camera < 32
                    && (mask & (1u << (int)camera)) != 0
                    && width is > 0 and <= 16384
                    && height is > 0 and <= 16384
                    && fps is > 0 and <= 240;

                if (isVideo)
                {
                    if (sec >= hourUnix && sec < hourUnix + 3600)
                    {
                        emit(new VideoPacket(
                            (int)camera + 1,
                            (VideoCodec)channel,
                            (int)width,
                            (int)height,
                            (int)fps,
                            us,
                            data[i + 4],
                            data.Slice(i, len).ToArray()));
                    }
                }
                else if ((sec >= hourUnix && sec < hourUnix + 3600) || (ts >= hourUnix && ts < hourUnix + 3600))
                {
                    var payload = data.Slice(i, len);
                    if (TryDetectAudio(payload, out var audioCodec))
                    {
                        if (camera < 32 && (mask & (1u << (int)camera)) != 0 && sec >= hourUnix && sec < hourUnix + 3600)
                            emit(new AudioPacket((int)camera + 1, audioCodec, us, payload.ToArray()));
                    }
                    else
                    {
                        emit(new UnknownPacket((int)channel));
                    }
                }

                i += 44 + (int)padded;
            }
            searchPos = end;
        }
    }

    private static bool TryDetectAudio(ReadOnlySpan<byte> payload, out AudioCodec codec)
    {
        if (payload.Length >= 36 && payload[0] == 'R' && payload[1] == 'I' && payload[2] == 'F' && payload[3] == 'F'
            && payload[8] == 'W' && payload[9] == 'A' && payload[10] == 'V' && payload[11] == 'E')
        {
            codec = AudioCodec.WavePcm;
            return true;
        }

        int pos = 0, count = 0;
        while (pos < payload.Length)
        {
            if (pos + 7 > payload.Length) { codec = default; return false; }
            if (payload[pos] != 0xFF || (payload[pos + 1] & 0xF6) != 0xF0) { codec = default; return false; }
            int rateIdx = (payload[pos + 2] >> 2) & 15;
            int channels = ((payload[pos + 2] & 1) << 2) | (payload[pos + 3] >> 6);
            if (rateIdx >= AacRates.Length || channels is < 1 or > 6) { codec = default; return false; }
            int frameLen = ((payload[pos + 3] & 3) << 11) | (payload[pos + 4] << 3) | (payload[pos + 5] >> 5);
            int hdrLen = (payload[pos + 1] & 1) != 0 ? 7 : 9;
            if (frameLen <= hdrLen || pos + frameLen > payload.Length) { codec = default; return false; }
            pos += frameLen;
            count++;
        }
        codec = AudioCodec.AacAdts;
        return count > 0;
    }
}
