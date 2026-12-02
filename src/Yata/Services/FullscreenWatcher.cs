using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Yata.Interop;

namespace Yata.Services;

/// <summary>
/// Watches the window in front: a full-screen app on the notch's monitor, or (fork) a maximized one,
/// and which program it belongs to. Reacts to Windows' foreground/minimize/move events right away,
/// with a once-per-second check as a backstop that also keeps the notch above other topmost windows.
/// </summary>
public sealed class FullscreenWatcher : IDisposable
{
    private const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
    private const uint EVENT_SYSTEM_MINIMIZESTART = 0x0016;
    private const uint EVENT_SYSTEM_MINIMIZEEND = 0x0017;
    private const uint EVENT_OBJECT_LOCATIONCHANGE = 0x800B;
    private const uint WINEVENT_OUTOFCONTEXT = 0x0000;
    private const uint WINEVENT_SKIPOWNPROCESS = 0x0002;
    private const int OBJID_WINDOW = 0;

    private delegate void WinEventProc(IntPtr hook, uint evt, IntPtr hwnd, int idObject, int idChild, uint thread, uint time);

    [DllImport("user32.dll")]
    private static extern IntPtr SetWinEventHook(uint eventMin, uint eventMax, IntPtr module, WinEventProc proc,
        uint processId, uint threadId, uint flags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWinEvent(IntPtr hook);

    private readonly IntPtr _ownWindow;
    private readonly uint _ownProcess = (uint)Environment.ProcessId;
    private readonly DispatcherTimer _timer;
    private readonly WinEventProc _proc; // Kept in a field: Windows calls it long after Start returns.
    private readonly List<IntPtr> _hooks = new();
    private uint _namedPid;
    private string? _namedApp;

    public FullscreenWatcher(IntPtr ownWindow)
    {
        _ownWindow = ownWindow;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) => Check(keepTopmost: true);
        _proc = OnWinEvent;
    }

    public bool IsFullscreen { get; private set; }

    /// <summary>Fork: a normal maximized window is in front on the notch's monitor.</summary>
    public bool IsMaximized { get; private set; }

    /// <summary>The program in front when it's full screen or maximized ("firefox"), else null.</summary>
    public string? CoveringApp { get; private set; }

    /// <summary>Programs seen maximized or full screen since Yata started, for Settings to offer as exceptions.</summary>
    public static SortedSet<string> SeenApps { get; } = new(StringComparer.OrdinalIgnoreCase);

    public event Action? Changed;

    public void Start()
    {
        _timer.Start();
        foreach (var (min, max) in new[]
                 {
                     (EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND),
                     (EVENT_SYSTEM_MINIMIZESTART, EVENT_SYSTEM_MINIMIZEEND),
                     (EVENT_OBJECT_LOCATIONCHANGE, EVENT_OBJECT_LOCATIONCHANGE),
                 })
        {
            var hook = SetWinEventHook(min, max, IntPtr.Zero, _proc, 0, 0, WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS);
            if (hook != IntPtr.Zero)
                _hooks.Add(hook);
        }
        Check(keepTopmost: true);
    }

    public void Dispose()
    {
        _timer.Stop();
        foreach (var hook in _hooks)
            UnhookWinEvent(hook);
        _hooks.Clear();
    }

    private void OnWinEvent(IntPtr hook, uint evt, IntPtr hwnd, int idObject, int idChild, uint thread, uint time)
    {
        if (idObject != OBJID_WINDOW || idChild != 0)
            return;
        // Location changes come for every window; only the front window's matter (maximizing,
        // restoring, snapping it).
        if (evt == EVENT_OBJECT_LOCATIONCHANGE && hwnd != NativeMethods.GetForegroundWindow())
            return;
        Check(keepTopmost: false);
    }

    private void Check(bool keepTopmost)
    {
        IntPtr foreground = NativeMethods.GetForegroundWindow();
        bool fullscreen = DetectFullscreen(foreground);
        bool maximized = !fullscreen && DetectMaximized(foreground);
        string? app = fullscreen || maximized ? AppOf(foreground) : null;
        if (app != null)
            SeenApps.Add(app);

        if (fullscreen != IsFullscreen || maximized != IsMaximized || app != CoveringApp)
        {
            IsFullscreen = fullscreen;
            IsMaximized = maximized;
            CoveringApp = app;
            Changed?.Invoke();
        }

        if (keepTopmost && !fullscreen)
            NativeMethods.KeepTopmost(_ownWindow);
    }

    /// <summary>
    /// Windows says the user is busy or in quiet time ("Do not disturb" and the like): reminders come
    /// without the chime.
    /// </summary>
    public static bool WindowsWantsQuiet() =>
        NativeMethods.SHQueryUserNotificationState(out int state) == 0 &&
        state is NativeMethods.QUNS_BUSY or NativeMethods.QUNS_QUIET_TIME;

    /// <summary>A window that could cover the notch: not Yata's own, not the desktop or the taskbar.</summary>
    private bool IsCandidate(IntPtr window)
    {
        if (window == IntPtr.Zero || window == _ownWindow ||
            window == NativeMethods.GetShellWindow() || window == NativeMethods.GetDesktopWindow())
            return false;
        NativeMethods.GetWindowThreadProcessId(window, out uint pid);
        if (pid == _ownProcess)
            return false; // Yata's Settings, maximized, shouldn't hide the notch.
        return NativeMethods.GetClassName(window) is not ("Progman" or "WorkerW" or "Shell_TrayWnd");
    }

    private bool OnOurMonitor(IntPtr window) =>
        NativeMethods.MonitorFromWindow(window, NativeMethods.MONITOR_DEFAULTTONEAREST) ==
        NativeMethods.MonitorFromWindow(_ownWindow, NativeMethods.MONITOR_DEFAULTTONEAREST);

    private bool DetectMaximized(IntPtr foreground) =>
        IsCandidate(foreground) && NativeMethods.IsZoomed(foreground) && OnOurMonitor(foreground);

    private bool DetectFullscreen(IntPtr foreground)
    {
        if (NativeMethods.SHQueryUserNotificationState(out int state) == 0 &&
            (state == NativeMethods.QUNS_RUNNING_D3D_FULL_SCREEN || state == NativeMethods.QUNS_PRESENTATION_MODE))
            return true;

        if (!IsCandidate(foreground))
            return false;

        // A normal maximized window overhangs the screen edges, so it can look full screen with an
        // auto-hidden taskbar. Borderless "maximized" windows (many players and games) are real full screen.
        if (NativeMethods.IsZoomed(foreground) && NativeMethods.HasCaption(foreground))
            return false;

        if (!OnOurMonitor(foreground))
            return false;

        IntPtr monitor = NativeMethods.MonitorFromWindow(foreground, NativeMethods.MONITOR_DEFAULTTONEAREST);
        var info = new NativeMethods.MONITORINFO { cbSize = Marshal.SizeOf<NativeMethods.MONITORINFO>() };
        if (!NativeMethods.GetMonitorInfo(monitor, ref info) || !NativeMethods.GetWindowRect(foreground, out var rect))
            return false;

        var screen = info.rcMonitor;
        return rect.Left <= screen.Left && rect.Top <= screen.Top &&
               rect.Right >= screen.Right && rect.Bottom >= screen.Bottom;
    }

    /// <summary>The program's name ("firefox"), cached for the last process asked about.</summary>
    private string? AppOf(IntPtr window)
    {
        if (window == IntPtr.Zero)
            return null;
        NativeMethods.GetWindowThreadProcessId(window, out uint pid);
        if (pid == 0)
            return null;
        if (pid != _namedPid)
        {
            _namedPid = pid;
            try
            {
                using var process = Process.GetProcessById((int)pid);
                _namedApp = Normalize(process.ProcessName);
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                _namedApp = null; // Gone already, or not ours to look at.
            }
        }
        return _namedApp;
    }

    /// <summary>"C:\...\Firefox.exe " → "firefox": how program names are compared and stored.</summary>
    public static string Normalize(string name)
    {
        name = name.Trim().Trim('"');
        int slash = name.LastIndexOfAny(new[] { '\\', '/' });
        if (slash >= 0)
            name = name[(slash + 1)..];
        if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            name = name[..^4];
        return name.Trim().ToLowerInvariant();
    }

    public static bool IsException(IEnumerable<string>? exceptions, string? app) =>
        app != null && exceptions != null && exceptions.Any(e => Normalize(e) == app);
}
