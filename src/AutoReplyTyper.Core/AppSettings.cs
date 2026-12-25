namespace AutoReplyTyper.Core;

public enum ThemeChoice { System, Light, Dark }
public enum DockSide { Right, Left }
public enum HotKeyChoice { CtrlAltSpace, CtrlShiftSpace, CtrlAltR, None }

public sealed record AppSettings
{
    public ReplyLanguage Language { get; init; } = ReplyLanguage.Ar;
    public ThemeChoice Theme { get; init; } = ThemeChoice.System;
    public DockSide Side { get; init; } = DockSide.Right;
    public HotKeyChoice HotKey { get; init; } = HotKeyChoice.CtrlAltSpace;
    public string TitleAr { get; init; } = "فريق الدعم الفني";
    public string TitleEn { get; init; } = "UHB Support Team";
}

public sealed class SettingsStore(string directory)
{
    readonly JsonFile<AppSettings> _file = new(Path.Combine(directory, "settings.json"));
    public LoadResult<AppSettings> Load() => _file.Load();
    public void Save(AppSettings settings) => _file.Save(settings);
}
