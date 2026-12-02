using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using Yata.Helpers;
using Yata.Interop;

namespace Yata.Services;

/// <param name="Cpu">0–100, like Task Manager.</param>
/// <param name="Gpu">0–100 (busiest GPU's busiest engine); null when Windows doesn't report it.</param>
/// <param name="Standby">The standby list (cached memory that ISLC and friends clear); null if unknown.</param>
public sealed record SystemSample(double Cpu, double? Gpu, ulong RamUsed, ulong RamTotal, ulong? Standby)
{
    public double RamPercent => RamTotal == 0 ? 0 : 100.0 * RamUsed / RamTotal;
}

/// <summary>
/// CPU, GPU, RAM and standby memory, sampled every couple of seconds from Windows' own performance
/// counters. All local: nothing is sent anywhere. Sampled off the UI thread; only the result is posted.
/// </summary>
public sealed class SystemStatsService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(2);

    private readonly Dispatcher _dispatcher;
    private readonly AppStore _store;
    private CancellationTokenSource? _cts;

    public SystemStatsService(Dispatcher dispatcher, AppStore store)
    {
        _dispatcher = dispatcher;
        _store = store;
    }

    public SystemSample? Current { get; private set; }
    public event Action? Changed;

    public bool IsOn => _store.Settings.SystemStatsEnabled;

    public void Start()
    {
        if (!IsOn || _cts != null)
            return;
        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        _ = Task.Run(() => RunAsync(token), token);
    }

    public void Stop()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
        if (Current != null)
        {
            Current = null;
            Changed?.Invoke();
        }
    }

    public void ApplySettings()
    {
        if (IsOn)
            Start();
        else
            Stop();
    }

    private async Task RunAsync(CancellationToken token)
    {
        try
        {
            using var sampler = new Sampler();
            using var timer = new PeriodicTimer(Interval);
            sampler.Collect(); // Rates (CPU, GPU) need two readings.
            while (await timer.WaitForNextTickAsync(token))
            {
                var sample = sampler.Read();
                if (sample == null)
                    continue;
                _ = _dispatcher.BeginInvoke(() =>
                {
                    if (token.IsCancellationRequested)
                        return;
                    Current = sample;
                    Changed?.Invoke();
                });
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            Log.Error("system-stats", "Parou de ler os contadores", ex);
        }
    }

    /// <summary>One PDH query, opened once and read on each tick.</summary>
    private sealed class Sampler : IDisposable
    {
        private readonly IntPtr _query;
        private readonly IntPtr _cpu, _gpu, _standbyCore, _standbyNormal, _standbyReserve;

        public Sampler()
        {
            if (Pdh.PdhOpenQueryW(null, IntPtr.Zero, out _query) != 0)
                throw new InvalidOperationException("PdhOpenQuery failed");
            // "% Processor Utility" is what Task Manager shows (counts turbo); "% Processor Time" is the fallback.
            _cpu = Add(@"\Processor Information(_Total)\% Processor Utility");
            if (_cpu == IntPtr.Zero)
                _cpu = Add(@"\Processor(_Total)\% Processor Time");
            _gpu = Add(@"\GPU Engine(*)\Utilization Percentage");
            _standbyCore = Add(@"\Memory\Standby Cache Core Bytes");
            _standbyNormal = Add(@"\Memory\Standby Cache Normal Priority Bytes");
            _standbyReserve = Add(@"\Memory\Standby Cache Reserve Bytes");
        }

        private IntPtr Add(string path) =>
            Pdh.PdhAddEnglishCounterW(_query, path, IntPtr.Zero, out var counter) == 0 ? counter : IntPtr.Zero;

        public void Collect() => Pdh.PdhCollectQueryData(_query);

        public SystemSample? Read()
        {
            if (Pdh.PdhCollectQueryData(_query) != 0)
                return null;

            var memory = new Pdh.MemoryStatusEx { Length = (uint)Marshal.SizeOf<Pdh.MemoryStatusEx>() };
            if (!Pdh.GlobalMemoryStatusEx(ref memory))
                return null;

            double cpu = Math.Clamp(Pdh.GetDouble(_cpu) ?? 0, 0, 100);
            var engines = Pdh.GetDoubleArray(_gpu);
            double? gpu = engines == null || engines.Count == 0 ? null : SystemStatsFormat.GpuPercent(engines);

            ulong? standby = null;
            long core = Pdh.GetLarge(_standbyCore) ?? -1, normal = Pdh.GetLarge(_standbyNormal) ?? -1,
                 reserve = Pdh.GetLarge(_standbyReserve) ?? -1;
            if (core >= 0 && normal >= 0 && reserve >= 0)
                standby = (ulong)(core + normal + reserve);

            return new SystemSample(cpu, gpu, memory.TotalPhys - memory.AvailPhys, memory.TotalPhys, standby);
        }

        public void Dispose() => Pdh.PdhCloseQuery(_query);
    }
}

/// <summary>Turning samples into text and numbers; no Windows calls, so it can be tested.</summary>
public static class SystemStatsFormat
{
    /// <summary>
    /// Like Task Manager: the processes using one engine add up, and the GPU shows its busiest engine.
    /// Instances look like "pid_1234_luid_0x0_0xC3F2_phys_0_eng_0_engtype_3D"; with two GPUs, the busier one wins.
    /// </summary>
    public static double GpuPercent(IEnumerable<KeyValuePair<string, double>> instances)
    {
        var perEngine = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, value) in instances)
        {
            int at = name.IndexOf("luid_", StringComparison.OrdinalIgnoreCase);
            string engine = at >= 0 ? name[at..] : name;
            perEngine[engine] = perEngine.GetValueOrDefault(engine) + value;
        }
        double busiest = 0;
        foreach (var value in perEngine.Values)
            busiest = Math.Max(busiest, value);
        return Math.Clamp(busiest, 0, 100);
    }

    public static string Percent(double value) => Math.Round(value).ToString("0", CultureInfo.InvariantCulture) + "%";

    /// <summary>"9.1 GB", "512 MB": one decimal in GB, in the interface's culture.</summary>
    public static string Bytes(ulong bytes, IFormatProvider culture)
    {
        const double Gb = 1024d * 1024 * 1024;
        const double Mb = 1024d * 1024;
        return bytes >= Gb
            ? (bytes / Gb).ToString("0.0", culture) + " GB"
            : (bytes / Mb).ToString("0", culture) + " MB";
    }

    /// <summary>The open notch's line: "CPU 12% · GPU 30% · RAM 9.1 / 15.7 GB · Standby 3.2 GB".</summary>
    public static string Line(SystemSample s, IFormatProvider culture, string standbyLabel)
    {
        const double Gb = 1024d * 1024 * 1024;
        var line = $"CPU {Percent(s.Cpu)}";
        if (s.Gpu is double gpu)
            line += $" · GPU {Percent(gpu)}";
        line += $" · RAM {(s.RamUsed / Gb).ToString("0.0", culture)} / {(s.RamTotal / Gb).ToString("0.0", culture)} GB";
        if (s.Standby is ulong standby)
            line += $" · {standbyLabel} {Bytes(standby, culture)}";
        return line;
    }
}
