using System.Runtime.InteropServices;

[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

namespace AutoReplyTyper.Services;

/// <summary>The Windows functions the program calls directly.</summary>
static unsafe partial class Native
{
    // Windows and the foreground ----------------------------------------------------------------

    public const int ASFW_ANY = -1;
    public const uint EVENT_SYSTEM_FOREGROUND = 3;
    public const uint WINEVENT_SKIPOWNPROCESS = 2;
    public const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

    public delegate void WinEventProc(nint hook, uint @event, nint window, int objectId, int childId, uint thread, uint time);

    [LibraryImport("user32.dll")]
    public static partial nint GetForegroundWindow();

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool SetForegroundWindow(nint window);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool AllowSetForegroundWindow(int processId);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool IsWindow(nint window);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool IsWindowVisible(nint window);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool IsIconic(nint window);

    [LibraryImport("user32.dll")]
    public static partial uint GetWindowThreadProcessId(nint window, out uint processId);

    [LibraryImport("user32.dll", EntryPoint = "GetClassNameW")]
    private static partial int GetClassName(nint window, char* name, int length);

    [LibraryImport("user32.dll")]
    public static partial nint SetWinEventHook(uint first, uint last, nint module, WinEventProc proc, uint process, uint thread, uint flags);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool UnhookWinEvent(nint hook);

    [LibraryImport("dwmapi.dll")]
    public static partial int DwmSetWindowAttribute(nint window, int attribute, in int value, int size);

    public static string GetClassName(nint window)
    {
        var buffer = stackalloc char[256];
        return new string(buffer, 0, GetClassName(window, buffer, 256));
    }

    // Clipboard ---------------------------------------------------------------------------------

    [LibraryImport("user32.dll")]
    public static partial uint GetClipboardSequenceNumber();

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool OpenClipboard(nint owner);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseClipboard();

    public static bool IsClipboardFree() => OpenClipboard(0) && CloseClipboard();

    // Keyboard ----------------------------------------------------------------------------------

    public const int WM_HOTKEY = 0x0312;
    public const uint MOD_ALT = 1, MOD_CONTROL = 2, MOD_SHIFT = 4, MOD_NOREPEAT = 0x4000;
    public const ushort
        VK_RETURN = 0x0D, VK_SHIFT = 0x10, VK_CONTROL = 0x11, VK_MENU = 0x12,
        VK_SPACE = 0x20, VK_V = 0x56, VK_LWIN = 0x5B, VK_RWIN = 0x5C;
    const uint INPUT_KEYBOARD = 1, KEYEVENTF_KEYUP = 2;

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool RegisterHotKey(nint window, int id, uint modifiers, uint key);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool UnregisterHotKey(nint window, int id);

    [LibraryImport("user32.dll")]
    private static partial short GetAsyncKeyState(int key);

    [LibraryImport("user32.dll", EntryPoint = "MapVirtualKeyW")]
    private static partial uint MapVirtualKey(uint code, uint mapType);

    [LibraryImport("user32.dll")]
    private static partial uint SendInput(uint count, Input* inputs, int size);

    [StructLayout(LayoutKind.Sequential)]
    struct Input { public uint Type; public InputData Data; }

    [StructLayout(LayoutKind.Explicit)]
    struct InputData
    {
        [FieldOffset(0)] public KeyboardInput Keyboard;
        [FieldOffset(0)] public MouseInput Mouse; // the largest member; gives the union its real size
    }

    [StructLayout(LayoutKind.Sequential)]
    struct KeyboardInput { public ushort Key, Scan; public uint Flags, Time; public nint Extra; }

    [StructLayout(LayoutKind.Sequential)]
    struct MouseInput { public int X, Y; public uint Data, Flags, Time; public nint Extra; }

    public static bool IsKeyDown(ushort key) => GetAsyncKeyState(key) < 0;

    public static bool SendCtrlV()
    {
        var inputs = stackalloc Input[4] { Key(VK_CONTROL), Key(VK_V), Key(VK_V, up: true), Key(VK_CONTROL, up: true) };
        return SendInput(4, inputs, sizeof(Input)) == 4;

        static Input Key(ushort key, bool up = false) => new()
        {
            Type = INPUT_KEYBOARD,
            Data = new() { Keyboard = new() { Key = key, Scan = (ushort)MapVirtualKey(key, 0), Flags = up ? KEYEVENTF_KEYUP : 0 } },
        };
    }

    // Administrator windows ---------------------------------------------------------------------

    const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000, TOKEN_QUERY = 8;
    const int TokenElevation = 20, ERROR_ACCESS_DENIED = 5;

    [LibraryImport("kernel32.dll")]
    private static partial nint OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint processId);

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseHandle(nint handle);

    [LibraryImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool OpenProcessToken(nint process, uint access, out nint token);

    [LibraryImport("advapi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetTokenInformation(nint token, int kind, out int value, int size, out int needed);

    /// <summary>
    /// False for a window that runs as administrator when we do not: Windows drops our keys without
    /// reporting an error, so sending them would look like success.
    /// </summary>
    public static bool AcceptsOurKeys(nint window)
    {
        if (Environment.IsPrivilegedProcess) return true;

        GetWindowThreadProcessId(window, out var processId);
        var process = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, processId);
        if (process == 0) return true; // unknown, so try
        try
        {
            if (!OpenProcessToken(process, TOKEN_QUERY, out var token))
                return Marshal.GetLastPInvokeError() != ERROR_ACCESS_DENIED;
            try { return !GetTokenInformation(token, TokenElevation, out var elevated, sizeof(int), out _) || elevated == 0; }
            finally { CloseHandle(token); }
        }
        finally { CloseHandle(process); }
    }
}
