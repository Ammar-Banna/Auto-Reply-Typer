using System.Windows;

namespace AutoReplyTyper.Services;

enum InsertOutcome { Inserted, CopiedOnly, ClipboardBusy }

/// <summary>
/// Inserts text by pasting it: the whole reply arrives at once, symbols and line breaks included,
/// and nothing is interpreted as a key press. The previous clipboard content is put back afterwards.
/// </summary>
static class InsertionService
{
    /// <summary>How long the target gets to read the clipboard. Too short, and a slow program pastes the previous content.</summary>
    static readonly TimeSpan PasteTime = TimeSpan.FromMilliseconds(1500);
    static readonly TimeSpan SettleTime = TimeSpan.FromMilliseconds(80);

    static readonly ushort[] InterferingKeys =
        [Native.VK_CONTROL, Native.VK_SHIFT, Native.VK_MENU, Native.VK_LWIN, Native.VK_RWIN, Native.VK_RETURN];

    // What to put back, and the clipboard number that means our reply is still waiting to be replaced by it.
    static DataObject? _previous;
    static uint _pendingReply;

    public static async Task<InsertOutcome> InsertAsync(nint target, string text)
    {
        // Right after another insertion the clipboard still holds that reply; keep what was there before it.
        if (Native.GetClipboardSequenceNumber() != _pendingReply)
            _previous = await ClipboardService.SnapshotAsync();

        if (!await ClipboardService.CopyAsync(text)) return InsertOutcome.ClipboardBusy;
        var reply = Native.GetClipboardSequenceNumber();

        if (!await PasteInto(target))
        {
            _previous = null; // the reply stays on the clipboard for the user to paste
            return InsertOutcome.CopiedOnly;
        }

        _pendingReply = reply;
        _ = RestoreLater(reply);
        return InsertOutcome.Inserted;
    }

    static async Task RestoreLater(uint reply)
    {
        await Task.Delay(PasteTime);
        // Someone copied something else, or a newer insertion took over.
        if (Native.GetClipboardSequenceNumber() != reply) return;
        var previous = _previous;
        (_previous, _pendingReply) = (null, 0);
        await ClipboardService.RestoreAsync(previous);
    }

    static async Task<bool> PasteInto(nint target)
    {
        if (target == 0 || !Native.AcceptsOurKeys(target)) return false;
        if (!await BringForward(target) || !Native.SendCtrlV()) return false;

        // The keys go to whatever has the foreground, so make sure that was still the target.
        await Task.Delay(SettleTime);
        return Native.GetForegroundWindow() == target;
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
            await Task.Delay(SettleTime);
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
