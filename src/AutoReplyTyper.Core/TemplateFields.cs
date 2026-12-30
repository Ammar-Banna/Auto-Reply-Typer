using System.Text.RegularExpressions;

namespace AutoReplyTyper.Core;

/// <summary>Finds and fills <c>[Placeholders]</c>. A placeholder starts with a letter and fits on one line.</summary>
public static partial class TemplateFields
{
    // Not straight after a Latin letter or digit, so code such as items[index] is left alone.
    // Arabic letters are allowed there, because prefixes are joined to the word: لـ[اسم العميل].
    [GeneratedRegex(@"(?<![A-Za-z0-9_])\[(\p{L}[^\[\]\r\n]{0,59})\]")]
    private static partial Regex Field();

    public static IReadOnlyList<string> Extract(string text) =>
        [.. Field().Matches(text).Select(match => match.Groups[1].Value).Distinct()];

    /// <summary>Fields without a value stay as written.</summary>
    public static string Fill(string text, IReadOnlyDictionary<string, string> values) =>
        Field().Replace(text, match =>
            values.TryGetValue(match.Groups[1].Value, out var value) && !string.IsNullOrWhiteSpace(value) ? value : match.Value);
}
