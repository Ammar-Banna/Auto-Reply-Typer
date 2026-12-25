using System.IO;
using System.Runtime.InteropServices;
using System.Windows;

namespace AutoReplyTyper.Services;

enum InsertOutcome { Inserted, CopiedOnly, ClipboardBusy }

/// <summary>
/// Inserts text by pasting it: the whole reply arrives at once, symbols and line breaks included,
/// and nothing is interpreted as a key press. The previous clipboard content is put back afterwards.
/// </summary>
static class InsertionService
{
    static readonly TimeSpan PasteTime = TimeSpan.FromMilliseconds(700);
    static readonly TimeSpan Settle = TimeSpan.FromMilliseconds(80);
    static readonly string[] KeptFormats =
        [DataFormats.UnicodeText, DataFormats.Html, DataFormats.Rtf, DataFormats.FileDrop, DataFormats.Bitmap];
    static readonly ushort[] InterferingKeys =
        [Native.VK_CONTROL, Native.VK_SHIFT, Native.VK_MENU, Native.VK_LWIN, Native.VK_RWIN, Native.VK_RETURN];

    public static async Task<InsertOutcome> InsertAsync(nint target, string text)
    {
        var previous = Snapshot();
        if (!await CopyAsync(text)) return InsertOutcome.ClipboardBusy;
        var ours = Native.GetClipboardSequenceNumber();

        if (target == 0) return InsertOutcome.CopiedOnly;
        if (!await BringForward(target) || !Native.SendCtrlV()) return InsertOutcome.CopiedOnly;
        // The keys go to whatever has the foreground, so make sure that was still the target.
        await Task.Delay(Settle);
        if (Native.GetForegroundWindow() != target) return InsertOutcome.CopiedOnly;

        await Task.Delay(PasteTime);
        if (Native.GetClipboardSequenceNumber() == ours) await TryClipboard(() => Restore(previous));
        return InsertOutcome.Inserted;
    }

    public static Task<bool> CopyAsync(string text)
    {
        var data = new DataObject();
        data.SetText(text.ReplaceLineEndings("\r\n"), TextDataFormat.UnicodeText);
        // Replies would otherwise flood the Win+V history and sync to other devices.
        data.SetData("ExcludeClipboardContentFromMonitorProcessing", new MemoryStream(new byte[4]));
        return TryClipboard(() => Clipboard.SetDataObject(data, copy: true));
    }

    static DataObject? Snapshot()
    {
        try
        {
            var current = Clipboard.GetDataObject();
            if (current is null) return null;
            var copy = new DataObject();
            foreach (var format in KeptFormats)
                if (current.GetDataPresent(format, false) && current.GetData(format, false) is { } value)
                    copy.SetData(format, value);
            return copy;
        }
        catch (Exception e) when (e is ExternalException or OutOfMemoryException) { return null; }
    }

    static void Restore(DataObject? previous)
    {
        if (previous?.GetFormats(false).Length > 0) Clipboard.SetDataObject(previous, copy: true);
        else Clipboard.Clear();
    }

    /// <summary>Another program may hold the clipboard for a moment, so try for about half a second.</summary>
    static async Task<bool> TryClipboard(Action action)
    {
        for (var attempt = 0; attempt < 6; attempt++)
        {
            try { action(); return true; }
            catch (ExternalException) { await Task.Delay(80); }
        }
        return false;
    }

    /// <summary>
    /// Activates the target and waits for it to stay active: right after one of our dialogs closes,
    /// Windows may hand the foreground back to the panel once more.
    /// </summary>
    static async Task<bool> BringForward(nint target)
    {
        for (var attempt = 0; attempt < 4; attempt++)
        {
            Native.SetForegroundWindow(target);
            // A held shortcut key would turn Ctrl+V into something else.
            if (!await Until(() => Native.GetForegroundWindow() == target && !InterferingKeys.Any(Native.IsKeyDown))) return false;
            await Task.Delay(Settle);
            if (Native.GetForegroundWindow() == target) return true;
        }
        return false;
    }

    static async Task<bool> Until(Func<bool> condition)
    {
        for (var waited = 0; waited < 1500; waited += 15)
        {
            if (condition()) return true;
            await Task.Delay(15);
        }
        return false;
    }
}
