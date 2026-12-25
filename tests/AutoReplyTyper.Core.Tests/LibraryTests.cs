using AutoReplyTyper.Core;

namespace AutoReplyTyper.Core.Tests;

public class LibraryTests
{
    static Reply R(string title, string body = "body", ReplyLanguage lang = ReplyLanguage.Ar, string category = "", bool fav = false) =>
        new() { Title = title, Body = body, Language = lang, Category = category, IsFavorite = fav };

    [Fact]
    public void Two_replies_with_the_same_title_are_both_kept()
    {
        var library = new ReplyLibrary([R("شكر", "a")]);
        library.Add(R("شكر", "b"));
        Assert.Equal(["a", "b"], library.All.Select(r => r.Body));
        Assert.True(library.HasTitle(ReplyLanguage.Ar, " شكر ", except: null));
        Assert.False(library.HasTitle(ReplyLanguage.En, "شكر", except: null));
        Assert.True(library.HasTitle(ReplyLanguage.Ar, "شكر", except: library.All[0].Id));
    }

    [Fact]
    public void A_removed_reply_returns_to_its_old_position()
    {
        var (a, b, c) = (R("a"), R("b"), R("c"));
        var library = new ReplyLibrary([a, b, c]);
        var removed = library.Remove(b.Id)!;
        Assert.Equal(["a", "c"], library.All.Select(r => r.Title));
        library.Restore(removed);
        Assert.Equal(["a", "b", "c"], library.All.Select(r => r.Title));
    }

    [Fact]
    public void Restore_is_safe_after_the_list_shrinks()
    {
        var (a, b) = (R("a"), R("b"));
        var library = new ReplyLibrary([a, b]);
        var removed = library.Remove(b.Id)!;
        library.Remove(a.Id);
        library.Restore(removed);
        Assert.Equal("b", Assert.Single(library.All).Title);
    }

    [Fact]
    public void Update_replaces_in_place_and_swap_exchanges_positions()
    {
        var (a, b) = (R("a"), R("b"));
        var library = new ReplyLibrary([a, b]);
        library.Update(a with { Title = "a2" });
        Assert.Equal(["a2", "b"], library.All.Select(r => r.Title));
        library.Swap(a.Id, b.Id);
        Assert.Equal(["b", "a2"], library.All.Select(r => r.Title));
    }

    [Fact]
    public void Merge_skips_identical_replies_and_renews_clashing_ids()
    {
        var a = R("a");
        var library = new ReplyLibrary([a]);
        var result = library.Merge([a, R("a"), a with { Body = "changed" }]);
        Assert.Equal((1, 2), (result.Added, result.Skipped));
        Assert.Equal(2, library.All.Select(r => r.Id).Distinct().Count());
    }

    [Fact]
    public void Filter_puts_favourites_first_and_keeps_order()
    {
        var all = new[] { R("1"), R("2", fav: true), R("3"), R("4", fav: true), R("en", lang: ReplyLanguage.En) };
        Assert.Equal(["2", "4", "1", "3"], ReplySearch.Filter(all, new(ReplyLanguage.Ar)).Select(r => r.Title));
    }

    [Fact]
    public void Filter_by_category_or_favourites()
    {
        var all = new[] { R("1", category: "شبكة"), R("2", category: "بريد", fav: true) };
        Assert.Equal("1", Assert.Single(ReplySearch.Filter(all, new(ReplyLanguage.Ar, Category: "شبكة"))).Title);
        Assert.Equal("2", Assert.Single(ReplySearch.Filter(all, new(ReplyLanguage.Ar, FavoritesOnly: true))).Title);
        Assert.Equal(["شبكة", "بريد"], ReplySearch.Categories(all, ReplyLanguage.Ar));
    }

    [Theory]
    [InlineData("اعاده", "إعادة كلمة المرور")]
    [InlineData("إِعَادَة", "اعاده كلمه المرور")]
    [InlineData("المرور كلمة", "إعادة كلمة المرور")]
    [InlineData("مستشفي", "مستشفى")]
    [InlineData("VPN", "مشكلة vpn")]
    public void Search_ignores_spelling_variants_and_word_order(string query, string title) =>
        Assert.Single(ReplySearch.Filter([R(title)], new(ReplyLanguage.Ar, query)));

    [Fact]
    public void Search_ranks_title_matches_above_body_matches()
    {
        var all = new[] { R("other", "printer is down", fav: true), R("Printer", "x") };
        Assert.Equal(["Printer", "other"], ReplySearch.Filter(all, new(ReplyLanguage.Ar, "printer")).Select(r => r.Title));
        Assert.Empty(ReplySearch.Filter(all, new(ReplyLanguage.Ar, "scanner")));
    }
}
