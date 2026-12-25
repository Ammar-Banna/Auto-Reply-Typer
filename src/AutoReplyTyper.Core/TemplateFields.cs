using System.Text.RegularExpressions;

namespace AutoReplyTyper.Core;

/// <summary>Finds and fills <c>[Placeholders]</c>. A placeholder starts with a letter and fits on one line.</summary>
public static partial class TemplateFields
{
    // Not preceded by a word character, so code such as items[index] is left alone.
    [GeneratedRegex(@"(?<!\w)\[(\p{L}[^\[\]\r\n]{0,39})\]")]
    private static partial Regex Field();

    public static IReadOnlyList<string> Extract(string text) =>
        [.. Field().Matches(text).Select(m => m.Groups[1].Value).Distinct()];

    public static string Fill(string text, IReadOnlyDictionary<string, string> values) =>
        Field().Replace(text, m =>
            values.TryGetValue(m.Groups[1].Value, out var value) && !string.IsNullOrWhiteSpace(value) ? value : m.Value);
}
