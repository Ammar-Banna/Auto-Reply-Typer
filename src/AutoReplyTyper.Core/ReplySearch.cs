using System.Globalization;
using System.Text;

namespace AutoReplyTyper.Core;

public sealed record ReplyQuery(
    ReplyLanguage Language, string Text = "", string? Category = null, bool FavoritesOnly = false);

public static class ReplySearch
{
    /// <summary>Matching replies: title matches first, then favourites, then library order.</summary>
    public static IReadOnlyList<Reply> Filter(IEnumerable<Reply> replies, ReplyQuery query)
    {
        var words = Normalize(query.Text).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return [.. replies
            .Where(r => r.Language == query.Language
                && (query.Category is null || r.Category == query.Category)
                && (!query.FavoritesOnly || r.IsFavorite))
            .Select(r => (Reply: r, Title: Normalize(r.Title)))
            .Where(x => words.All(Normalize($"{x.Title}\n{x.Reply.Category}\n{x.Reply.Body}").Contains))
            .OrderByDescending(x => words.All(x.Title.Contains))
            .ThenByDescending(x => x.Reply.IsFavorite)
            .Select(x => x.Reply)];
    }

    public static IReadOnlyList<string> Categories(IEnumerable<Reply> replies, ReplyLanguage language) =>
        [.. replies.Where(r => r.Language == language && r.Category.Length > 0).Select(r => r.Category).Distinct()];

    /// <summary>Folds case, diacritics, tatweel and the Arabic letters people type interchangeably.</summary>
    public static string Normalize(string text)
    {
        var result = new StringBuilder(text.Length);
        // FormD splits آ أ إ ؤ ئ and accented Latin letters into a base letter plus a mark we drop.
        foreach (var c in text.Normalize(NormalizationForm.FormD))
        {
            if (c == 'ـ' || char.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            result.Append(c switch
            {
                'ٱ' => 'ا',
                'ى' => 'ي',
                'ة' => 'ه',
                _ => char.ToLowerInvariant(c),
            });
        }
        return result.ToString();
    }
}
