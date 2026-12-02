using System.Collections.Generic;
using System.Globalization;
using Yata.Services;

namespace Yata.Tests;

/// <summary>GPU engines adding up like Task Manager, and the open notch's stats line.</summary>
public class SystemStatsTests
{
    private static KeyValuePair<string, double> Engine(int pid, string luid, int eng, double value) =>
        new($"pid_{pid}_luid_0x00000000_{luid}_phys_0_eng_{eng}_engtype_3D", value);

    [Fact]
    public void ProcessesOnOneEngineAddUp()
    {
        var gpu = SystemStatsFormat.GpuPercent(new[] { Engine(1, "0xA", 0, 20), Engine(2, "0xA", 0, 15) });
        Assert.Equal(35, gpu, 3);
    }

    [Fact]
    public void BusiestEngineAndGpuWins()
    {
        var gpu = SystemStatsFormat.GpuPercent(new[]
        {
            Engine(1, "0xA", 0, 30), Engine(1, "0xA", 1, 60), // dGPU: copy engine busier
            Engine(2, "0xB", 0, 40),                          // iGPU
        });
        Assert.Equal(60, gpu, 3);
    }

    [Fact]
    public void GpuIsCappedAt100()
    {
        Assert.Equal(100, SystemStatsFormat.GpuPercent(new[] { Engine(1, "0xA", 0, 80), Engine(2, "0xA", 0, 70) }), 3);
    }

    [Fact]
    public void LineShowsEverythingKnown()
    {
        const ulong Gb = 1024UL * 1024 * 1024;
        var s = new SystemSample(12.4, 30, 9 * Gb + Gb / 10, 16 * Gb, 3 * Gb);
        Assert.Equal("CPU 12% · GPU 30% · RAM 9.1 / 16.0 GB · Standby 3.0 GB",
            SystemStatsFormat.Line(s, CultureInfo.InvariantCulture, "Standby"));
    }

    [Fact]
    public void LineLeavesOutWhatWindowsDidNotReport()
    {
        const ulong Gb = 1024UL * 1024 * 1024;
        var s = new SystemSample(5, null, 4 * Gb, 8 * Gb, null);
        Assert.Equal("CPU 5% · RAM 4.0 / 8.0 GB", SystemStatsFormat.Line(s, CultureInfo.InvariantCulture, "Standby"));
    }
}
