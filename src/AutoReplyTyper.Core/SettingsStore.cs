namespace AutoReplyTyper.Core;

public sealed class SettingsStore(string directory)
{
    const int CurrentVersion = 1;

    readonly JsonFile<SettingsDocument> _file = new(Path.Combine(directory, "settings.json"));

    public AppSettings Load()
    {
        var document = _file.Load().Value;
        var settings = document.ToSettings();
        return document.Version < CurrentVersion ? WithoutOldTitles(settings) : settings;
    }

    public void Save(AppSettings settings) => _file.Save(SettingsDocument.From(settings, CurrentVersion));

    /// <summary>Version 2.0 saved its default titles to disk; replace them unless the user chose their own.</summary>
    static AppSettings WithoutOldTitles(AppSettings settings) => settings with
    {
        TitleAr = settings.TitleAr == "فريق الدعم الفني" ? AppSettings.DefaultTitleAr : settings.TitleAr,
        TitleEn = settings.TitleEn == "UHB Support Team" ? AppSettings.DefaultTitleEn : settings.TitleEn,
    };

    /// <summary>The settings as stored. Files from before 2.2 have no version, which reads as zero.</summary>
    sealed record SettingsDocument
    {
        static readonly AppSettings Defaults = new();

        public int Version { get; init; }
        public ReplyLanguage Language { get; init; } = Defaults.Language;
        public ThemeChoice Theme { get; init; } = Defaults.Theme;
        public DockSide Side { get; init; } = Defaults.Side;
        public HotKeyChoice HotKey { get; init; } = Defaults.HotKey;
        public string? TitleAr { get; init; }
        public string? TitleEn { get; init; }

        public static SettingsDocument From(AppSettings settings, int version) => new()
        {
            Version = version,
            Language = settings.Language,
            Theme = settings.Theme,
            Side = settings.Side,
            HotKey = settings.HotKey,
            TitleAr = settings.TitleAr,
            TitleEn = settings.TitleEn,
        };

        public AppSettings ToSettings() => new()
        {
            Language = Language,
            Theme = Theme,
            Side = Side,
            HotKey = HotKey,
            TitleAr = string.IsNullOrWhiteSpace(TitleAr) ? Defaults.TitleAr : TitleAr,
            TitleEn = string.IsNullOrWhiteSpace(TitleEn) ? Defaults.TitleEn : TitleEn,
        };
    }
}
