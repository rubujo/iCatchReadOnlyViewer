namespace iCatchReadOnlyViewer;

// -----------------------------------------------------------------------------
// Domain Models (C# 15 Union Types)
// -----------------------------------------------------------------------------
public enum VideoCodec { Hevc = 2, H264 = 3 }
public enum AudioCodec { AacAdts = 128, WavePcm = 129 }

public sealed record VideoPacket(
    int Camera,
    VideoCodec Codec,
    int Width,
    int Height,
    int Fps,
    long Us,
    byte NalType,
    byte[] Payload);

public sealed record AudioPacket(
    int Camera,
    AudioCodec Codec,
    long Us,
    byte[] Payload);

public sealed record UnknownPacket(int Channel);

public union ParsedRecord(VideoPacket, AudioPacket, UnknownPacket);

public sealed record HourEntry(long HourUnix, DateTimeOffset TaipeiTime, long Offset, ulong MinuteMask, int DiskPos, long? EndOffset = null);
public sealed record IndexAnomaly(int DiskPos, string Tag, DateTimeOffset TaipeiTime, uint Ts, ulong Mask, long Offset, string Reason);
public sealed record IndexReport(SortedDictionary<long, HourEntry> Hours, List<IndexAnomaly> Anomalies, int TotalMatches);
