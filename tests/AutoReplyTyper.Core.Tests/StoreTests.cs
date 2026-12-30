using AutoReplyTyper.Core;

namespace AutoReplyTyper.Core.Tests;

public sealed class StoreTests : IDisposable
{
    readonly string _dir = Directory.CreateTempSubdirectory("art-").FullName;
    string RepliesPath => Path.Combine(_dir, "replies.json");
    public void Dispose() => Directory.Delete(_dir, true);

    static Reply Sample => new()
    {
        Title = "رمز", Body = "50% + (a) {b} ~ ^\nسطر 👍",
        Language = ReplyLanguage.Ar, IsFavorite = true,
    };

    [Fact]
    public void Replies_survive_a_round_trip_exactly()
    {
        var store = new ReplyStore(_dir);
        Assert.Equal(LoadStatus.Missing, store.Load().Status);
        store.Save([Sample with { Id = Guid.Empty }, Sample]);
        var loaded = store.Load();
        Assert.Equal(LoadStatus.Ok, loaded.Status);
        Assert.Equal(Sample.Body, loaded.Value[1].Body);
        Assert.True(loaded.Value[1].IsFavorite);
        Assert.DoesNotContain(loaded.Value, r => r.Id == Guid.Empty);
        Assert.Contains("سطر", File.ReadAllText(RepliesPath));
    }

    [Theory]
    [InlineData("{ \"replies\": [ {")]
    [InlineData("")]
    [InlineData("null")]
    public void A_damaged_file_is_set_aside_and_the_backup_is_used(string damaged)
    {
        var store = new ReplyStore(_dir);
        store.Save([Sample]);
        store.Save([Sample, Sample with { Id = Guid.NewGuid() }]);
        File.WriteAllText(RepliesPath, damaged);
        var loaded = store.Load();
        Assert.Equal(LoadStatus.RecoveredFromBackup, loaded.Status);
        Assert.Single(loaded.Value);
        Assert.Equal(damaged, File.ReadAllText(Assert.Single(Directory.GetFiles(_dir, "*.damaged-*"))));
        Assert.Equal(LoadStatus.Ok, store.Load().Status);
    }

    [Fact]
    public void Damage_without_a_backup_is_reported()
    {
        File.WriteAllText(RepliesPath, "oops");
        Assert.Equal(LoadStatus.Lost, new ReplyStore(_dir).Load().Status);
        Assert.Single(Directory.GetFiles(_dir, "*.damaged-*"));
    }

    [Fact]
    public void A_missing_file_with_a_backup_is_recovered()
    {
        var store = new ReplyStore(_dir);
        store.Save([Sample]);
        File.Move(RepliesPath, RepliesPath + ".bak");
        Assert.Equal(LoadStatus.RecoveredFromBackup, store.Load().Status);
    }

    [Fact]
    public void Incomplete_entries_are_tolerated()
    {
        File.WriteAllText(RepliesPath, """{"replies":[null,{"title":"x"},{"title":"ok","body":"b","category":null}]}""");
        Assert.Equal("ok", Assert.Single(new ReplyStore(_dir).Load().Value).Title);
    }

    [Fact]
    public void Settings_round_trip_and_fall_back_to_defaults()
    {
        var store = new SettingsStore(_dir);
        Assert.Equal(new AppSettings(), store.Load());
        var changed = new AppSettings { Language = ReplyLanguage.En, Theme = ThemeChoice.Dark, Side = DockSide.Left, TitleAr = "أنا" };
        store.Save(changed);
        Assert.Equal(changed, store.Load());
    }

    [Fact]
    public void Old_default_titles_are_replaced_but_custom_ones_stay()
    {
        File.WriteAllText(Path.Combine(_dir, "settings.json"), """{"titleAr":"فريق الدعم الفني","titleEn":"My replies"}""");
        var loaded = new SettingsStore(_dir).Load();
        Assert.Equal(("الردود السريعة", "My replies"), (loaded.TitleAr, loaded.TitleEn));
    }

    [Fact]
    public void An_old_default_title_chosen_again_is_kept()
    {
        var store = new SettingsStore(_dir);
        store.Save(new AppSettings { TitleAr = "فريق الدعم الفني" });
        Assert.Equal("فريق الدعم الفني", store.Load().TitleAr);
    }

    [Fact]
    public void A_missing_title_falls_back_to_the_default()
    {
        File.WriteAllText(Path.Combine(_dir, "settings.json"), """{"titleAr":null,"titleEn":" "}""");
        Assert.Equal(new AppSettings(), new SettingsStore(_dir).Load());
    }

    [Fact]
    public void One_bad_value_does_not_cost_the_other_replies()
    {
        File.WriteAllText(RepliesPath, """
            {"replies":[{"title":"a","body":"1"},{"id":"x","title":" b ","body":"2","language":"Fr","isFavorite":"yes"},{"title":5,"body":"3"},7]}
            """);
        var loaded = new ReplyStore(_dir).Load();
        Assert.Equal(LoadStatus.Ok, loaded.Status);
        Assert.Equal(["a", "b"], loaded.Value.Select(r => r.Title));
    }

    [Fact]
    public async Task A_file_locked_for_a_moment_is_still_read()
    {
        var store = new ReplyStore(_dir);
        store.Save([Sample]);
        var locked = new FileStream(RepliesPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        var release = Task.Delay(200).ContinueWith(_ => locked.Dispose());
        Assert.Single(store.Load().Value);
        await release;
    }

    [Fact]
    public void A_file_that_stays_locked_is_not_mistaken_for_damage()
    {
        var store = new ReplyStore(_dir);
        store.Save([Sample]);
        using (new FileStream(RepliesPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            Assert.Throws<IOException>(() => store.Load());
        Assert.Single(store.Load().Value);
    }

    [Fact]
    public void Imports_the_old_xml_format()
    {
        var en = Directory.CreateDirectory(Path.Combine(_dir, "text", "EN")).FullName;
        var ar = Directory.CreateDirectory(Path.Combine(_dir, "text", "AR")).FullName;
        File.WriteAllText(Path.Combine(en, "A_B.xml"), "<Button><DisplayName>A/B</DisplayName><Tag>l1\r\n[X] 👍</Tag><Language>EN</Language></Button>");
        File.WriteAllText(Path.Combine(ar, "قديم.xml"), "<Button><Tag>نص</Tag></Button>");
        File.WriteAllText(Path.Combine(ar, "bad.xml"), "<Button>");
        var result = LegacyXmlImporter.ImportFolder(Path.Combine(_dir, "text"));
        Assert.Equal(1, result.Failed);
        var a = result.Replies.Single(r => r.Language == ReplyLanguage.En);
        Assert.Equal(("A/B", "l1\n[X] 👍"), (a.Title, a.Body));
        var b = result.Replies.Single(r => r.Language == ReplyLanguage.Ar);
        Assert.Equal(("قديم", "نص"), (b.Title, b.Body));
    }

    [Fact]
    public void First_run_prefers_old_replies_and_fills_the_empty_language()
    {
        var en = Directory.CreateDirectory(Path.Combine(_dir, "text", "EN")).FullName;
        File.WriteAllText(Path.Combine(en, "mine.xml"), "<Button><DisplayName>Mine</DisplayName><Tag>t</Tag></Button>");
        var first = StarterReplies.ForFirstRun(Path.Combine(_dir, "text"));
        Assert.Equal("Mine", Assert.Single(first.Replies, r => r.Language == ReplyLanguage.En).Title);
        Assert.Contains(first.Replies, r => r.Language == ReplyLanguage.Ar);
        File.WriteAllText(Path.Combine(en, "bad.xml"), "<Button>");
        Assert.Equal(1, StarterReplies.ForFirstRun(Path.Combine(_dir, "text")).Failed);
        var clean = StarterReplies.ForFirstRun(Path.Combine(_dir, "nothing")).Replies;
        Assert.Contains(clean, r => r.Title == "Leave Request");
        Assert.Equal(clean.Count, clean.Select(r => r.Id).Distinct().Count());
    }

    [Fact]
    public void Exported_file_can_be_imported_again()
    {
        var path = Path.Combine(_dir, "export.json");
        ReplyFile.Export(path, [Sample]);
        var result = ReplyFile.Import([path, Path.Combine(_dir, "missing.json")]);
        Assert.Equal(1, result.Failed);
        Assert.Equal(Sample.Body, Assert.Single(result.Replies).Body);
    }

    [Theory]
    [InlineData("""{"name":"something else"}""")]
    [InlineData("""[{"title":"a","body":"b"}]""")]
    [InlineData("""{"replies":[{"title":"\ud83d","body":"b"}]}""")]
    public void A_file_that_is_not_an_export_is_reported(string content)
    {
        var path = Path.Combine(_dir, "other.json");
        File.WriteAllText(path, content);
        Assert.Equal(1, ReplyFile.Import([path]).Failed);
    }

    [Fact]
    public void Old_replies_are_read_from_any_folder_name_and_never_pull_in_other_files()
    {
        var folder = Directory.CreateDirectory(Path.Combine(_dir, "a%41 #b")).FullName;
        File.WriteAllText(Path.Combine(_dir, "secret.txt"), "SECRET");
        var path = Path.Combine(folder, "a.xml");
        File.WriteAllText(path, $"""<!DOCTYPE b [<!ENTITY e SYSTEM "{new Uri(Path.Combine(_dir, "secret.txt"))}">]><Button><Tag>x&e;y</Tag></Button>""");
        Assert.DoesNotContain(ReplyFile.Import([path]).Replies, r => r.Body.Contains("SECRET"));
        File.WriteAllText(path, "<Button><Tag>x</Tag></Button>");
        Assert.Single(ReplyFile.Import([path]).Replies);
    }
}
