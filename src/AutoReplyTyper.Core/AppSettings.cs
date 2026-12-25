namespace AutoReplyTyper.Core;

public enum ThemeChoice { System, Light, Dark }
public enum DockSide { Right, Left }
public enum HotKeyChoice { CtrlAltSpace, CtrlShiftSpace, CtrlAltR, None }

public sealed record AppSettings
{
    const string DefaultTitleAr = "الردود السريعة", DefaultTitleEn = "Quick Replies";

    public ReplyLanguage Language { get; init; } = ReplyLanguage.Ar;
    public ThemeChoice Theme { get; init; } = ThemeChoice.System;
    public DockSide Side { get; init; } = DockSide.Right;
    public HotKeyChoice HotKey { get; init; } = HotKeyChoice.CtrlAltSpace;
    public string TitleAr { get; init; } = DefaultTitleAr;
    public string TitleEn { get; init; } = DefaultTitleEn;

    /// <summary>Version 2.0 saved its default titles to disk; replace them unless the user chose their own.</summary>
    internal AppSettings WithoutOldTitles() => this with
    {
        TitleAr = TitleAr == "فريق الدعم الفني" ? DefaultTitleAr : TitleAr,
        TitleEn = TitleEn == "UHB Support Team" ? DefaultTitleEn : TitleEn,
    };
}

public sealed class SettingsStore(string directory)
{
    readonly JsonFile<AppSettings> _file = new(Path.Combine(directory, "settings.json"));

    public LoadResult<AppSettings> Load()
    {
        var loaded = _file.Load();
        return loaded with { Value = loaded.Value.WithoutOldTitles() };
    }

    public void Save(AppSettings settings) => _file.Save(settings);
}
