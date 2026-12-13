namespace iCatchReadOnlyViewer.Tests;

/// <summary>匯出時 AAC 封包連續性判斷：每封包含多個 ADTS 畫格（時間戳相隔 1 秒）時，不可被拆成單獨封包。</summary>
public class AacContiguityTests
{
    private static byte[] Adts(int frames, int frameLen = 100)
    {
        var buf = new byte[frames * frameLen];
        for (int i = 0; i < frames; i++)
        {
            int o = i * frameLen;
            buf[o] = 0xFF; buf[o + 1] = 0xF1;
            buf[o + 2] = 0x40 | (8 << 2); // AAC-LC, 取樣率索引 8 = 16000 Hz
            buf[o + 3] = (byte)((frameLen >> 11) & 0x3);
            buf[o + 4] = (byte)((frameLen >> 3) & 0xFF);
            buf[o + 5] = (byte)((frameLen & 0x7) << 5);
        }
        return buf;
    }

    [Fact]
    public void AdtsDuration_CountsFrames()
    {
        Assert.Equal(64_000, MainForm.AdtsDurationUs(Adts(1)));
        Assert.Equal(1_024_000, MainForm.AdtsDurationUs(Adts(16)));
        Assert.Equal(0, MainForm.AdtsDurationUs(new byte[] { 1, 2, 3 }));
    }

    [Fact]
    public void OneSecondChunks_AreOneRun()
    {
        var chunks = new List<MainForm.AudioChunkMeta>();
        for (int i = 0; i < 5; i++)
            chunks.Add(new MainForm.AudioChunkMeta(i * 1_000_000L, i * 100, 100, 0, 0, 0, 1_024_000));
        Assert.Equal(5, MainForm.SelectContiguousAudioRun(chunks, AudioCodec.AacAdts).Count);
    }

    [Fact]
    public void RealGap_StillSplits()
    {
        var chunks = new List<MainForm.AudioChunkMeta>
        {
            new(0, 0, 100, 0, 0, 0, 1_024_000),
            new(1_000_000, 100, 100, 0, 0, 0, 1_024_000),
            new(10_000_000, 200, 50, 0, 0, 0, 1_024_000),
        };
        Assert.Equal(2, MainForm.SelectContiguousAudioRun(chunks, AudioCodec.AacAdts).Count);
    }
}

public class NonAsciiDigitTests
{
    [Fact]
    public void Mp4Regex_RejectsNonAsciiDigits()
    {
        string arabic = new string((char)0x0661, 1); // 阿拉伯-印度數字「１」；int.Parse 不接受，會丟 FormatException
        Assert.DoesNotMatch(MainForm.Mp4EventRegex, $"2026-11-30_090000_cam0{arabic}_640x368.mp4");
        Assert.Matches(MainForm.Mp4EventRegex, "2026-11-30_090000_cam01_640x368.mp4");
    }

    [Fact]
    public void PhysicalDrivePath_RejectsNonAsciiDigits()
    {
        string arabic = new string((char)0x0661, 1);
        Assert.Throws<ArgumentException>(() => new WindowsPhysicalDiskSource($@"\\.\PHYSICALDRIVE{arabic}", "m", 1));
        _ = new WindowsPhysicalDiskSource(@"\\.\PHYSICALDRIVE1", "m", 1);
    }
}

public class CultureInvariantTests
{
    [Fact]
    public void ExportFileNames_AreGregorianEvenUnderBuddhistCulture()
    {
        var old = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("th-TH");
            var dto = new DateTimeOffset(2026, 11, 30, 9, 0, 0, TimeSpan.FromHours(8));
            Assert.StartsWith("2569", dto.ToString("yyyy"));   // 前提：此文化確實會產生佛曆年
            string name = dto.ToString("yyyy-MM-dd_HH00", System.Globalization.CultureInfo.InvariantCulture);
            Assert.Equal("2026-11-30_0900", name);
        }
        finally { System.Globalization.CultureInfo.CurrentCulture = old; }
    }
}
