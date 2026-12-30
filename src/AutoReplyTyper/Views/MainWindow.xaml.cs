using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using AutoReplyTyper.Core;
using AutoReplyTyper.Services;

namespace AutoReplyTyper.Views;

/// <summary>The side panel. This file has the window itself; the list and its actions are in MainWindow.Replies.cs.</summary>
public partial class MainWindow : Window
{
    readonly ReplyStore _replyStore;
    readonly SettingsStore _settingsStore;
    readonly ReplyLibrary _library;
    readonly ForegroundTracker _tracker = new();

    AppSettings _settings;
    GlobalHotKey? _hotKey;

    /// <summary>Something the user must know about the loaded data. Shown once, in a message box.</summary>
    public string? StartNotice { get; init; }

    public MainWindow(ReplyStore replyStore, SettingsStore settingsStore, AppSettings settings, IEnumerable<Reply> replies)
    {
        (_replyStore, _settingsStore, _settings, _library) = (replyStore, settingsStore, settings, new(replies));
        InitializeComponent();

        SystemParameters.StaticPropertyChanged += OnSystemParameterChanged;
        Loaded += OnLoaded;
        Dock();
        RefreshAll();
    }

    // Opening and closing -----------------------------------------------------------------------

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _hotKey = new(new WindowInteropHelper(this).Handle, TogglePanel);
        RegisterHotKey();
    }

    void OnLoaded(object sender, RoutedEventArgs e)
    {
        SearchBox.Focus();
        // Once the panel has been drawn, so that a message box does not appear before it.
        Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () =>
        {
            if (!_replyStore.Exists) SaveReplies();
            if (StartNotice is not null) Alert.Show(StartNotice, MessageBoxImage.Warning);
        });
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        SystemParameters.StaticPropertyChanged -= OnSystemParameterChanged;
        _hotKey?.Dispose();
        _tracker.Dispose();
    }

    void OnClose(object sender, RoutedEventArgs e) => Close();

    // Showing and docking -----------------------------------------------------------------------

    public void ShowPanel()
    {
        WindowState = WindowState.Normal;
        Dock();
        Activate();
        FocusSearch();
    }

    void HidePanel() => WindowState = WindowState.Minimized;

    void TogglePanel()
    {
        if (ComponentDispatcher.IsThreadModal) return; // a dialog is open: the panel itself cannot take input
        if (IsActive) HidePanel();
        else ShowPanel();
    }

    void Dock()
    {
        var area = SystemParameters.WorkArea;
        Height = area.Height;
        Top = area.Top;
        Left = _settings.Side == DockSide.Right ? area.Right - Width : area.Left;
    }

    void OnSystemParameterChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SystemParameters.WorkArea)) Dock();
    }

    void OnMinimize(object sender, RoutedEventArgs e) => HidePanel();

    // Shortcuts ---------------------------------------------------------------------------------

    void RegisterHotKey()
    {
        if (!_hotKey!.Use(_settings.HotKey))
            Toast.Show(App.Text("HotKeyTaken", GlobalHotKey.Label(_settings.HotKey)));
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (Keyboard.Modifiers != ModifierKeys.Control) return;
        switch (e.Key)
        {
            case Key.N: Add(); break;
            case Key.F: FocusSearch(); break;
            case Key.Z when Toast.CanUndo && !SearchBox.IsKeyboardFocused: Toast.Undo(); break;
            default: return;
        }
        e.Handled = true;
    }

    void FocusSearch()
    {
        SearchBox.Focus();
        SearchBox.SelectAll();
    }

    // Settings ----------------------------------------------------------------------------------

    void OnSwitchSide(object sender, RoutedEventArgs e)
    {
        ChangeSettings(_settings with { Side = _settings.Side == DockSide.Right ? DockSide.Left : DockSide.Right });
        Dock();
    }

    void OnSwitchLanguage(object sender, RoutedEventArgs e)
    {
        ChangeSettings(_settings with { Language = _settings.Language == ReplyLanguage.Ar ? ReplyLanguage.En : ReplyLanguage.Ar });
        App.ApplyLanguage(_settings.Language);
        ClearFilters();
        Toast.Hide();
        RefreshAll();
    }

    void OnSettings(object sender, RoutedEventArgs e)
    {
        var dialog = new SettingsWindow(_settings, _library, SaveReplies) { Owner = this };
        if (dialog.ShowDialog() == true)
        {
            var hotKeyChanged = _settings.HotKey != dialog.Result.HotKey;
            ChangeSettings(dialog.Result);
            App.ApplyTheme(_settings.Theme);
            if (hotKeyChanged) RegisterHotKey();
        }
        RefreshAll(); // an import may have added replies even when the dialog was cancelled
    }

    void ChangeSettings(AppSettings settings)
    {
        _settings = settings;
        TrySave(() => _settingsStore.Save(settings));
    }

    // Saving ------------------------------------------------------------------------------------

    void SaveReplies() => TrySave(() => _replyStore.Save(_library.All));

    static void TrySave(Action save)
    {
        try { save(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Not a toast: the next one would replace it, and this must not go unnoticed.
            Alert.Show(App.Text("SaveFailed", e.Message), MessageBoxImage.Warning);
        }
    }
}
