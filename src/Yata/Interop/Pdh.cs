using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Yata.Interop;

/// <summary>
/// Windows performance counters (pdh.dll), the same ones Task Manager reads. Used directly instead of
/// System.Diagnostics.PerformanceCounter: no extra package, and wildcards ("GPU Engine(*)") in one call.
/// </summary>
internal static class Pdh
{
    public const uint PDH_FMT_DOUBLE = 0x200;
    public const uint PDH_FMT_LARGE = 0x400;
    private const uint PDH_MORE_DATA = 0x800007D2;
    // Valid and new data; anything else (an instance that just appeared, a counter gone) is skipped.
    private const uint PDH_CSTATUS_VALID_DATA = 0x0;
    private const uint PDH_CSTATUS_NEW_DATA = 0x1;

    [StructLayout(LayoutKind.Explicit)]
    public struct FmtCounterValue
    {
        [FieldOffset(0)] public uint CStatus;
        [FieldOffset(8)] public double DoubleValue;
        [FieldOffset(8)] public long LargeValue;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FmtCounterValueItem
    {
        public IntPtr Name;
        public FmtCounterValue Value;
    }

    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    public static extern uint PdhOpenQueryW(string? dataSource, IntPtr userData, out IntPtr query);

    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    public static extern uint PdhAddEnglishCounterW(IntPtr query, string path, IntPtr userData, out IntPtr counter);

    [DllImport("pdh.dll")]
    public static extern uint PdhCollectQueryData(IntPtr query);

    [DllImport("pdh.dll")]
    private static extern uint PdhGetFormattedCounterValue(IntPtr counter, uint format, out uint type, out FmtCounterValue value);

    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    private static extern uint PdhGetFormattedCounterArrayW(IntPtr counter, uint format, ref uint bufferSize,
        out uint itemCount, IntPtr buffer);

    [DllImport("pdh.dll")]
    public static extern uint PdhCloseQuery(IntPtr query);

    private static bool Valid(uint status) => status == PDH_CSTATUS_VALID_DATA || status == PDH_CSTATUS_NEW_DATA;

    public static double? GetDouble(IntPtr counter)
    {
        if (counter == IntPtr.Zero || PdhGetFormattedCounterValue(counter, PDH_FMT_DOUBLE, out _, out var v) != 0)
            return null;
        return Valid(v.CStatus) ? v.DoubleValue : null;
    }

    public static long? GetLarge(IntPtr counter)
    {
        if (counter == IntPtr.Zero || PdhGetFormattedCounterValue(counter, PDH_FMT_LARGE, out _, out var v) != 0)
            return null;
        return Valid(v.CStatus) ? v.LargeValue : null;
    }

    /// <summary>Every instance of a wildcard counter, by instance name; null if it couldn't be read.</summary>
    public static List<KeyValuePair<string, double>>? GetDoubleArray(IntPtr counter)
    {
        if (counter == IntPtr.Zero)
            return null;
        uint size = 0;
        uint status = PdhGetFormattedCounterArrayW(counter, PDH_FMT_DOUBLE, ref size, out uint count, IntPtr.Zero);
        if (status != PDH_MORE_DATA || size == 0)
            return status == 0 ? new() : null;

        IntPtr buffer = Marshal.AllocHGlobal((int)size);
        try
        {
            if (PdhGetFormattedCounterArrayW(counter, PDH_FMT_DOUBLE, ref size, out count, buffer) != 0)
                return null;
            var items = new List<KeyValuePair<string, double>>((int)count);
            int stride = Marshal.SizeOf<FmtCounterValueItem>();
            for (int i = 0; i < count; i++)
            {
                var item = Marshal.PtrToStructure<FmtCounterValueItem>(buffer + i * stride);
                if (Valid(item.Value.CStatus))
                    items.Add(new(Marshal.PtrToStringUni(item.Name) ?? "", item.Value.DoubleValue));
            }
            return items;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhys;
        public ulong AvailPhys;
        public ulong TotalPageFile;
        public ulong AvailPageFile;
        public ulong TotalVirtual;
        public ulong AvailVirtual;
        public ulong AvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);
}
