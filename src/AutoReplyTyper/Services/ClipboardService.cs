using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;

namespace AutoReplyTyper.Services;

/// <summary>Puts replies on the clipboard, and saves and restores what was there before.</summary>
static class ClipboardService
{
    /// <summary>Asks Windows and clipboard managers not to record the content (Win+V history, sync to other devices).</summary>
    const string ExcludeFromHistory = "ExcludeClipboardContentFromMonitorProcessing";

    /// <summary>Copied first. Without the drop effect, a file cut in Explorer would be pasted as a copy.</summary>
    static readonly HashSet<string> MainFormats =
        [DataFormats.UnicodeText, DataFormats.Html, DataFormats.Rtf, DataFormats.FileDrop, DataFormats.Bitmap, "Preferred DropEffect"];

    /// <summary>
    /// Handles that cannot be copied as data, OLE's own bookkeeping, and text variants that Windows derives from Unicode text.
    /// </summary>
    static readonly HashSet<string> SkippedFormats =
    [
        DataFormats.EnhancedMetafile, DataFormats.MetafilePicture, DataFormats.Palette,
        "DataObject", "Ole Private Data",
        DataFormats.Text, DataFormats.OemText, DataFormats.StringFormat,
    ];

    /// <summary>Some programs produce each format on request, which can be slow for a large selection.</summary>
    static readonly TimeSpan SnapshotLimit = TimeSpan.FromMilliseconds(300);

    public static Task<bool> CopyAsync(string text)
    {
        var data = new DataObject();
        data.SetText(text.ReplaceLineEndings("\r\n"), TextDataFormat.UnicodeText);
        return SetAsync(data);
    }

    /// <summary>A copy of the current content, or null when there is none that can be read.</summary>
    public static async Task<DataObject?> SnapshotAsync()
    {
        DataObject? copy = null;
        await WhenFree(() => copy = Snapshot());
        return copy;
    }

    public static Task<bool> RestoreAsync(DataObject? previous) =>
        // Always excluded from the history: anything that belongs there was recorded when it was first
        // copied, and a password from a password manager must not end up there now.
        previous is null ? WhenFree(Clipboard.Clear) : SetAsync(previous);

    static Task<bool> SetAsync(DataObject data)
    {
        data.SetData(ExcludeFromHistory, new MemoryStream(new byte[4]));
        return WhenFree(() => Clipboard.SetDataObject(data, copy: true));
    }

    static DataObject? Snapshot()
    {
        if (Clipboard.GetDataObject() is not { } current) return null;

        var copy = new DataObject();
        var timer = Stopwatch.StartNew();
        foreach (var format in current.GetFormats(autoConvert: false).OrderByDescending(MainFormats.Contains))
        {
            if (SkippedFormats.Contains(format)) continue;
            if (!MainFormats.Contains(format) && timer.Elapsed > SnapshotLimit) break;
            if (TryRead(current, format) is { } value) copy.SetData(format, value);
        }
        return copy.GetFormats(autoConvert: false).Length > 0 ? copy : null;
    }

    static object? TryRead(IDataObject data, string format)
    {
        try { return data.GetData(format, autoConvert: false); }
        // Another program produces this value and can fail in any way; the other formats are still worth keeping.
        catch (Exception) { return null; }
    }

    /// <summary>Another program may hold the clipboard for a moment, so wait up to about a second for it.</summary>
    static async Task<bool> WhenFree(Action action)
    {
        for (var attempt = 0; attempt < 20; attempt++)
        {
            // WPF would retry by itself, but it blocks the panel for a second each time.
            if (Native.IsClipboardFree())
            {
                try { action(); return true; }
                catch (ExternalException) { }
            }
            await Task.Delay(50);
        }
        return false;
    }
}
