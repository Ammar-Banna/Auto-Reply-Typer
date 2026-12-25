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
    const string InstanceName = @"Local\AutoReplyTyper-6C0E3B52";

    /// <summary><c>--data folder</c> when given, otherwise <c>%APPDATA%\AutoReplyTyper</c>.</summary>
    public static string DataFolder { get; } =
        Environment.GetCommandLineArgs() is [_, "--data", var folder]
            ? Path.GetFullPath(folder)
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AutoReplyTyper");

    /// <summary>Raised after the effective theme changed.</summary>
    public static event Action? ThemeChanged;
    public static bool IsDark { get; private set; }

    static ThemeChoice _theme;
    Mutex? _instance;

    public static string Text(string key) => (string)Current.FindResource(key);
    public static string Text(string key, params object[] args) => string.Format(Text(key), args);

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        DispatcherUnhandledException += OnUnhandledException;

        _instance = new Mutex(true, InstanceName, out var isFirst);
        var showSignal = new EventWaitHandle(false, EventResetMode.AutoReset, InstanceName + "-show");
        if (!isFirst)
        {
            Native.AllowSetForegroundWindow(Native.ASFW_ANY);
            showSignal.Set();
            Shutdown();
            return;
        }

        var panel = new MainWindow(new ReplyStore(DataFolder), new SettingsStore(DataFolder));
        MainWindow = panel;
        ThreadPool.RegisterWaitForSingleObject(showSignal,
            (_, _) => Dispatcher.BeginInvoke(panel.ShowPanel), null, Timeout.Infinite, executeOnlyOnce: false);
        SystemEvents.UserPreferenceChanged += (_, _) => Dispatcher.BeginInvoke(() => ApplyTheme(_theme));
        panel.Show();
    }

    public static void ApplyLanguage(ReplyLanguage language) =>
        Replace(0, language == ReplyLanguage.Ar ? "Resources/Strings.ar.xaml" : "Resources/Strings.en.xaml");

    public static void ApplyTheme(ThemeChoice theme)
    {
        _theme = theme;
        IsDark = theme == ThemeChoice.Dark || (theme == ThemeChoice.System && SystemUsesDark());
        Replace(1, IsDark ? "Themes/Dark.xaml" : "Themes/Light.xaml");
        ThemeChanged?.Invoke();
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

    static void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        try
        {
            Directory.CreateDirectory(DataFolder);
            File.AppendAllText(Path.Combine(DataFolder, "error.log"), $"{DateTime.Now:s} {e.Exception}\n\n");
        }
        catch (Exception logging) when (logging is IOException or UnauthorizedAccessException) { }

        // Without a panel there is nothing left to return to, so let the process end.
        if (Current.MainWindow is not { IsLoaded: true }) return;
        MessageBox.Show(Text("UnexpectedError"), "Auto Reply Typer", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
