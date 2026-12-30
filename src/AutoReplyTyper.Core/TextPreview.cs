namespace AutoReplyTyper.Core;

/// <summary>Shortens reply text for display.</summary>
public static class TextPreview
{
    /// <summary>The start of the text on a single line.</summary>
    public static string OneLine(string text) =>
        string.Join(' ', Shorten(text, 200).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>At most <paramref name="length"/> characters and an ellipsis, without cutting an emoji in half.</summary>
    public static string Shorten(string text, int length)
    {
        if (text.Length <= length) return text;
        var end = char.IsHighSurrogate(text[length - 1]) ? length - 1 : length;
        return text[..end] + "…";
    }
}
