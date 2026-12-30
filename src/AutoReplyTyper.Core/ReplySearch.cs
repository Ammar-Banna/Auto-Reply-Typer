using System.Globalization;
using System.Text;

namespace AutoReplyTyper.Core;

public sealed record ReplyQuery(ReplyLanguage Language, string Text = "", bool FavoritesOnly = false);

public static class ReplySearch
{
    /// <summary>Matching replies: title matches first, then favourites, then library order.</summary>
    public static IReadOnlyList<Reply> Filter(IEnumerable<Reply> replies, ReplyQuery query)
    {
        var words = Normalize(query.Text).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return [.. replies
            .Where(r => r.Language == query.Language && (r.IsFavorite || !query.FavoritesOnly))
            .Select(r => (Reply: r, Title: Normalize(r.Title), Body: Normalize(r.Body)))
            .Where(x => words.All(word => x.Title.Contains(word) || x.Body.Contains(word)))
            .OrderByDescending(x => words.All(x.Title.Contains))
            .ThenByDescending(x => x.Reply.IsFavorite)
            .Select(x => x.Reply)];
    }

    /// <summary>Folds case, diacritics, tatweel, digits and the Arabic letters people type interchangeably.</summary>
    public static string Normalize(string text)
    {
        var result = new StringBuilder(text.Length);
        // FormD splits آ أ إ ؤ ئ and accented Latin letters into a base letter plus a mark we drop.
        foreach (var c in WithoutBrokenCharacters(text).Normalize(NormalizationForm.FormD))
        {
            if (c == 'ـ' || char.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            result.Append(Fold(c));
        }
        return result.ToString();
    }

    static char Fold(char c) => c switch
    {
        'ٱ' => 'ا',
        'ى' or 'ی' => 'ي',
        'ک' => 'ك',
        'ة' => 'ه',
        >= '٠' and <= '٩' => (char)(c - '٠' + '0'),
        >= '۰' and <= '۹' => (char)(c - '۰' + '0'), // Persian digits
        _ => char.ToLowerInvariant(c),
    };

    /// <summary>Half an emoji, left by a cut in the wrong place, would make <c>string.Normalize</c> throw.</summary>
    static string WithoutBrokenCharacters(string text) =>
        text.Any(char.IsSurrogate) ? string.Concat(text.EnumerateRunes()) : text;
}
