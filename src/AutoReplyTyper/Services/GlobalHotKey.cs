using System.Windows.Interop;
using AutoReplyTyper.Core;

namespace AutoReplyTyper.Services;

sealed class GlobalHotKey : IDisposable
{
    const int Id = 1;
    readonly HwndSource _source;
    readonly Action _pressed;

    public GlobalHotKey(nint window, Action pressed)
    {
        _pressed = pressed;
        _source = HwndSource.FromHwnd(window)!;
        _source.AddHook(OnMessage);
    }

    public static string Label(HotKeyChoice choice) => choice switch
    {
        HotKeyChoice.CtrlAltSpace => "Ctrl+Alt+Space",
        HotKeyChoice.CtrlShiftSpace => "Ctrl+Shift+Space",
        HotKeyChoice.CtrlAltR => "Ctrl+Alt+R",
        _ => App.Text("HotKeyNone"),
    };

    /// <summary>Returns false when another program already owns the shortcut.</summary>
    public bool Use(HotKeyChoice choice)
    {
        Native.UnregisterHotKey(_source.Handle, Id);
        var (modifiers, key) = choice switch
        {
            HotKeyChoice.CtrlAltSpace => (Native.MOD_CONTROL | Native.MOD_ALT, (uint)Native.VK_SPACE),
            HotKeyChoice.CtrlShiftSpace => (Native.MOD_CONTROL | Native.MOD_SHIFT, (uint)Native.VK_SPACE),
            HotKeyChoice.CtrlAltR => (Native.MOD_CONTROL | Native.MOD_ALT, (uint)'R'),
            _ => (0u, 0u),
        };
        return key == 0 || Native.RegisterHotKey(_source.Handle, Id, modifiers | Native.MOD_NOREPEAT, key);
    }

    nint OnMessage(nint window, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == Native.WM_HOTKEY && wParam == Id) { handled = true; _pressed(); }
        return 0;
    }

    public void Dispose()
    {
        Native.UnregisterHotKey(_source.Handle, Id);
        _source.RemoveHook(OnMessage);
    }
}
