namespace iCatchReadOnlyViewer.Tests;

public class ICatchParserTests
{
    [Fact]
    public void ParseIndexDetailed_ValidEntry_ProducesHourWithOffset()
    {
        var report = ICatchParser.ParseIndexDetailed(TestData.BuildIndex(TestData.Hour, ptr: 3));
        Assert.Single(report.Hours);
        var e = report.Hours[TestData.Hour];
        Assert.Equal(ICatchParser.DataBase + 3L * 65536, e.Offset);
        Assert.Empty(report.Anomalies);
    }

    [Fact]
    public void ParseIndexDetailed_TimestampOutsideHour_IsAnomaly()
    {
        var report = ICatchParser.ParseIndexDetailed(TestData.BuildIndex(TestData.Hour, 1, tsOverride: (uint)(TestData.Hour + 7200)));
        Assert.Empty(report.Hours);
        Assert.Contains(report.Anomalies, a => a.Reason == "ts_out_of_hour");
    }

    [Fact]
    public void ParseIndexDetailed_ZeroMask_IsAnomaly()
    {
        var report = ICatchParser.ParseIndexDetailed(TestData.BuildIndex(TestData.Hour, 1, mask: 0));
        Assert.Empty(report.Hours);
        Assert.Contains(report.Anomalies, a => a.Reason == "invalid_minute_mask");
    }

    [Fact]
    public void ParseIndexDetailed_TruncatedBuffer_DoesNotThrow()
    {
        var full = TestData.BuildIndex(TestData.Hour, 1);
        var report = ICatchParser.ParseIndexDetailed(full[..110]);
        Assert.Empty(report.Hours);
    }

    [Fact]
    public void ParseWindow_VideoPacket_IsEmitted()
    {
        long us = (TestData.Hour + 20) * 1_000_000L;
        var data = TestData.BuildGroup(TestData.Hour, camera: 1, channel: 2, us);
        var got = new List<ParsedRecord>();
        ICatchParser.ParseWindow(data, data.Length, TestData.Hour, got.Add);
        var v = Assert.IsType<VideoPacket>(Assert.Single(got).Value);
        Assert.Equal(2, v.Camera);
        Assert.Equal(VideoCodec.Hevc, v.Codec);
        Assert.Equal(us, v.Us);
        Assert.Equal(64, v.Payload.Length);
    }

    [Fact]
    public void ParseWindow_PacketOutsideHour_IsDropped()
    {
        long us = (TestData.Hour + 7200) * 1_000_000L;
        var data = TestData.BuildGroup(TestData.Hour, 0, 3, us);
        var got = new List<ParsedRecord>();
        ICatchParser.ParseWindow(data, data.Length, TestData.Hour, got.Add);
        Assert.DoesNotContain(got, r => r.Value is VideoPacket);
    }

    [Fact]
    public void ParseWindow_RandomGarbage_NeverThrows()
    {
        var rng = new Random(1234);
        for (int n = 0; n < 200; n++)
        {
            var buf = new byte[rng.Next(0, 4096)];
            rng.NextBytes(buf);
            if (buf.Length > 400) { buf[10] = 0x34; buf[11] = 0x12; buf[12] = 0; buf[13] = 0; }
            ICatchParser.ParseWindow(buf, buf.Length, TestData.Hour, _ => { });
        }
    }

    [Fact]
    public void ScanChunkHours_FindsGroupHour()
    {
        var data = TestData.BuildGroup(TestData.Hour, 0, 2, (TestData.Hour + 5) * 1_000_000L);
        var hours = new Dictionary<long, (long MinStart, long MaxEnd)>();
        ICatchParser.ScanChunkHours(data, 1000, data.Length, hours);
        Assert.True(hours.ContainsKey(TestData.Hour));
        Assert.Equal(1000, hours[TestData.Hour].MinStart);
    }

    [Theory]
    [InlineData(VideoCodec.Hevc, 0x40, true)]   // VPS
    [InlineData(VideoCodec.Hevc, 0x02, false)]  // TRAIL_R
    [InlineData(VideoCodec.H264, 0x67, true)]   // SPS
    [InlineData(VideoCodec.H264, 0x41, false)]  // non-IDR slice
    public void IsKeyFrameNal_ClassifiesCorrectly(VideoCodec codec, byte nal, bool expected)
        => Assert.Equal(expected, ICatchParser.IsKeyFrameNal(codec, nal));
}
