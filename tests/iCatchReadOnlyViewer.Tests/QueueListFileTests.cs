namespace iCatchReadOnlyViewer.Tests;

public class QueueListFileTests
{
    private const long Hour = 1767999600; // 2026-01-09 23:00 UTC，整點

    private static ExportQueueJob Job(int s, int e, string dir, bool fast = false, bool audio = true, bool low = false) => new()
    {
        Entry = new HourEntry(Hour, DateTimeOffset.FromUnixTimeSeconds(Hour).ToOffset(TimeSpan.FromHours(8)), 0, 0xF, 0),
        StartSec = s, EndSec = e, OutputDir = dir, FastCopy = fast, IncludeAudio = audio, IncludeLowFps = low
    };

    [Fact]
    public void RoundTrip_PreservesJobDefinitions()
    {
        var json = QueueListFile.Serialize([Job(0, 3599, @"D:\out", fast: true), Job(60, 300, @"E:\x", audio: false, low: true)]);
        var (jobs, invalid) = QueueListFile.Parse(json);
        Assert.Equal(0, invalid);
        Assert.Equal(2, jobs.Count);
        Assert.Equal(new QueueListJob(Hour, 0, 3599, @"D:\out", true, true, false), jobs[0]);
        Assert.Equal(new QueueListJob(Hour, 60, 300, @"E:\x", false, false, true), jobs[1]);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{}")]
    [InlineData("{\"Format\":\"other\",\"Version\":1,\"Jobs\":[]}")]
    [InlineData("{\"Format\":\"icatch-export-queue\",\"Version\":99,\"Jobs\":[]}")]
    [InlineData("{\"Format\":\"icatch-export-queue\",\"Version\":1,\"Jobs\":null}")]
    public void Parse_RejectsWrongFormat(string json) =>
        Assert.Throws<InvalidDataException>(() => QueueListFile.Parse(json));

    [Fact]
    public void Parse_SkipsInvalidJobs()
    {
        var json = $$"""
        {"Format":"icatch-export-queue","Version":1,"Jobs":[
          {"HourUnix":{{Hour}},"StartSec":0,"EndSec":3599,"OutputDir":"D:\\ok","FastCopy":false,"IncludeAudio":true,"IncludeLowFps":false},
          {"HourUnix":{{Hour + 1}},"StartSec":0,"EndSec":10,"OutputDir":"D:\\a","FastCopy":false,"IncludeAudio":true,"IncludeLowFps":false},
          {"HourUnix":{{Hour}},"StartSec":500,"EndSec":10,"OutputDir":"D:\\a","FastCopy":false,"IncludeAudio":true,"IncludeLowFps":false},
          {"HourUnix":{{Hour}},"StartSec":0,"EndSec":4000,"OutputDir":"D:\\a","FastCopy":false,"IncludeAudio":true,"IncludeLowFps":false},
          {"HourUnix":{{Hour}},"StartSec":0,"EndSec":10,"OutputDir":"  ","FastCopy":false,"IncludeAudio":true,"IncludeLowFps":false},
          {"HourUnix":{{Hour}},"StartSec":0,"EndSec":10,"OutputDir":"relative\\dir","FastCopy":false,"IncludeAudio":true,"IncludeLowFps":false},
          null
        ]}
        """;
        var (jobs, invalid) = QueueListFile.Parse(json);
        Assert.Single(jobs);
        Assert.Equal(6, invalid);
    }
}

public class QueueListMessageTests
{
    [Fact]
    public void ListMessages_ContainRealNewline_NotLiteralBackslashN()
    {
        foreach (var s in new[] { iCatchReadOnlyViewer.Resources.Strings.Queue_ListSaved, iCatchReadOnlyViewer.Resources.Strings.Queue_ListLoaded })
        {
            Assert.Contains('\n', s);
            Assert.DoesNotContain("\\n", s);
        }
    }
}
