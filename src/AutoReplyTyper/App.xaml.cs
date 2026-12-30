using System.IO;
using System.Windows;
using System.Windows.Threading;
using AutoReplyTyper.Core;
using AutoReplyTyper.Services;
using AutoReplyTyper.Views;
using Microsoft.Win32;

namespace AutoReplyTyper;

public partial class App : Application
{
    // Positions in App.xaml of the dictionaries that are swapped at run time.
    const int StringsIndex = 0, ThemeIndex = 1;

    /// <summary><c>--data folder</c> when given, otherwise <c>%APPDATA%\AutoReplyTyper</c>.</summary>
    public static string DataFolder { get; } =
        Environment.GetCommandLineArgs() is [_, "--data", var folder]
            ? Path.GetFullPath(folder)
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AutoReplyTyper");

    /// <summary>Where version 1 kept its replies, beside the program.</summary>
    static string LegacyFolder => Path.Combine(AppContext.BaseDirectory, "data", "text");

    public static bool IsDark { get; private set; }

    static ThemeChoice _theme;
    SingleInstance? _instance;

    public static string Text(string key) => (string)Current.FindResource(key);
    public static string Text(string key, params object[] args) => string.Format(Text(key), args);

    // Starting ----------------------------------------------------------------------------------

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown; // a message box may close before there is a main window
        DispatcherUnhandledException += OnUnhandledException;

        _instance = SingleInstance.TryClaim();
        if (_instance is null || OpenPanel() is not { } panel)
        {
            Shutdown();
            return;
        }

        MainWindow = panel;
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        _instance.OnShowRequested(() => Dispatcher.BeginInvoke(panel.ShowPanel));
        SystemEvents.UserPreferenceChanged += (_, _) => Dispatcher.BeginInvoke(() => ApplyTheme(_theme));
        panel.Show();
    }

    /// <summary>Null when the data files cannot be opened. Starting without them could overwrite good replies.</summary>
    static MainWindow? OpenPanel()
    {
        var (replyStore, settingsStore) = (new ReplyStore(DataFolder), new SettingsStore(DataFolder));
        try
        {
            var settings = settingsStore.Load();
            ApplyLanguage(settings.Language);
            ApplyTheme(settings.Theme);

            var saved = replyStore.Load();
            var firstRun = saved.Status == LoadStatus.Missing ? StarterReplies.ForFirstRun(LegacyFolder) : null;
            return new MainWindow(replyStore, settingsStore, settings, firstRun?.Replies ?? saved.Value)
            {
                StartNotice = saved.Status switch
                {
                    LoadStatus.RecoveredFromBackup => Text("Recovered"),
                    LoadStatus.Lost => Text("Lost"),
                    _ => firstRun?.Failed > 0 ? Text("OldRepliesFailed", firstRun.Failed) : null,
                },
            };
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log(e);
            Alert.Show(Text("OpenFailed", e.Message), MessageBoxImage.Error);
            return null;
        }
    }

    // Language and theme ------------------------------------------------------------------------

    public static void ApplyLanguage(ReplyLanguage language) =>
        Replace(StringsIndex, language == ReplyLanguage.Ar ? "Resources/Strings.ar.xaml" : "Resources/Strings.en.xaml");

    public static void ApplyTheme(ThemeChoice theme)
    {
        _theme = theme;
        IsDark = theme == ThemeChoice.Dark || (theme == ThemeChoice.System && SystemUsesDark());
        Replace(ThemeIndex, IsDark ? "Themes/Dark.xaml" : "Themes/Light.xaml");
    }

    static void Replace(int index, string source)
    {
        var dictionaries = Current.Resources.MergedDictionaries;
        if (dictionaries[index].Source?.OriginalString != source)
            dictionaries[index] = new ResourceDictionary { Source = new Uri(source, UriKind.Relative) };
    }

    static bool SystemUsesDark() =>
        Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
            "AppsUseLightTheme", 1) is 0;

    // Errors ------------------------------------------------------------------------------------

    static void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log(e.Exception);
        Alert.Show(Text("UnexpectedError"), MessageBoxImage.Error);
        e.Handled = true;
        // Without a panel there is nothing left to return to.
        if (Current.MainWindow is not { IsLoaded: true }) Current.Shutdown(1);
    }

    static void Log(Exception exception)
    {
        try
        {
            Directory.CreateDirectory(DataFolder);
            File.AppendAllText(Path.Combine(DataFolder, "error.log"), $"{DateTime.Now:s} {exception}\n\n");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
