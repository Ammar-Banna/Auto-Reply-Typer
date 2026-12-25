namespace AutoReplyTyper.Services;

/// <summary>Remembers the last window the user worked in, so a click on the panel knows where to insert.</summary>
sealed class ForegroundTracker : IDisposable
{
    // Shell surfaces take the foreground in passing; none of them is a place to type a reply.
    static readonly HashSet<string> ShellClasses =
    [
        "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "Progman", "WorkerW", "NotifyIconOverflowWindow",
        "TopLevelWindowForOverflowXamlIsland", "ForegroundStaging", "MultitaskingViewFrame",
        "TaskSwitcherWnd", "XamlExplorerHostIslandWindow",
    ];

    readonly Native.WinEventProc _callback; // the hook does not keep the delegate alive
    readonly nint _hook;
    nint _last;

    public ForegroundTracker()
    {
        _callback = (_, _, window, _, _, _, _) => Remember(window);
        _hook = Native.SetWinEventHook(Native.EVENT_SYSTEM_FOREGROUND, Native.EVENT_SYSTEM_FOREGROUND,
            0, _callback, 0, 0, Native.WINEVENT_SKIPOWNPROCESS);
        Remember(Native.GetForegroundWindow());
    }

    /// <summary>The window to insert into, or zero when there is none that can be used.</summary>
    public nint Target =>
        Native.IsWindow(_last) && Native.IsWindowVisible(_last) && !Native.IsIconic(_last) ? _last : 0;

    void Remember(nint window)
    {
        if (window == 0) return;
        Native.GetWindowThreadProcessId(window, out var process);
        if (process != Environment.ProcessId && !ShellClasses.Contains(Native.GetClassName(window)))
            _last = window;
    }

    public void Dispose() => Native.UnhookWinEvent(_hook);
}
