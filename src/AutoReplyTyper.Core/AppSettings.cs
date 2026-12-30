namespace AutoReplyTyper.Core;

public enum ThemeChoice { System, Light, Dark }
public enum DockSide { Right, Left }
public enum HotKeyChoice { CtrlAltSpace, CtrlShiftSpace, CtrlAltR, None }

public sealed record AppSettings
{
    internal const string DefaultTitleAr = "الردود السريعة";
    internal const string DefaultTitleEn = "Quick Replies";

    public ReplyLanguage Language { get; init; } = ReplyLanguage.Ar;
    public ThemeChoice Theme { get; init; } = ThemeChoice.System;
    public DockSide Side { get; init; } = DockSide.Right;
    public HotKeyChoice HotKey { get; init; } = HotKeyChoice.CtrlAltSpace;
    public string TitleAr { get; init; } = DefaultTitleAr;
    public string TitleEn { get; init; } = DefaultTitleEn;

    /// <summary>The panel title in the current language.</summary>
    public string Title => Language == ReplyLanguage.Ar ? TitleAr : TitleEn;

    public AppSettings WithTitle(string title) =>
        Language == ReplyLanguage.Ar ? this with { TitleAr = title } : this with { TitleEn = title };
}
