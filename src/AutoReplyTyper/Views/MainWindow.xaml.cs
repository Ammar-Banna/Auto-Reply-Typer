using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using AutoReplyTyper.Core;
using AutoReplyTyper.Services;

namespace AutoReplyTyper.Views;

/// <summary>What one row shows.</summary>
sealed record ReplyRow(Reply Reply)
{
    public string Title => Reply.Title;
    public string Body => Reply.Body.Length > 600 ? Reply.Body[..600] + "…" : Reply.Body;
    public string Preview { get; } = string.Join(' ', Reply.Body.Split((char[]?)null, 30, StringSplitOptions.RemoveEmptyEntries));
    public bool IsFavorite => Reply.IsFavorite;
}

public partial class MainWindow : Window
{
    readonly ReplyStore _replyStore;
    readonly SettingsStore _settingsStore;
    readonly ReplyLibrary _library;
    readonly ForegroundTracker _tracker = new();
    readonly DispatcherTimer _toastTimer = new() { Interval = TimeSpan.FromSeconds(7) };

    AppSettings _settings;
    GlobalHotKey? _hotKey;
    RemovedReply? _undo;
    string? _category;
    bool _favoritesOnly;
    bool _inserting;

    public MainWindow(ReplyStore replyStore, SettingsStore settingsStore)
    {
        (_replyStore, _settingsStore) = (replyStore, settingsStore);
        _settings = settingsStore.Load().Value;
        App.ApplyLanguage(_settings.Language);
        App.ApplyTheme(_settings.Theme);
        InitializeComponent();

        var loaded = replyStore.Load();
        _library = new(loaded.Status == LoadStatus.Missing
            ? StarterReplies.ForFirstRun(Path.Combine(AppContext.BaseDirectory, "data", "text"))
            : loaded.Value);

        _toastTimer.Tick += (_, _) => HideToast();
        SystemParameters.StaticPropertyChanged += OnSystemParameterChanged;
        Loaded += (_, _) => SearchBox.Focus();
        Dock();
        RefreshAll();

        if (loaded.Status == LoadStatus.Missing) SaveReplies();
        else if (loaded.Status == LoadStatus.RecoveredFromBackup) ShowToast(App.Text("Recovered"));
        else if (loaded.Status == LoadStatus.Lost) ShowToast(App.Text("Lost"));
    }

    // Window ------------------------------------------------------------------------------------

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _hotKey = new(new WindowInteropHelper(this).Handle, TogglePanel);
        UseHotKey();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        SystemParameters.StaticPropertyChanged -= OnSystemParameterChanged;
        _hotKey?.Dispose();
        _tracker.Dispose();
    }

    void OnSystemParameterChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SystemParameters.WorkArea)) Dock();
    }

    void Dock()
    {
        var area = SystemParameters.WorkArea;
        Height = area.Height;
        Top = area.Top;
        Left = _settings.Side == DockSide.Right ? area.Right - Width : area.Left;
    }

    public void ShowPanel()
    {
        WindowState = WindowState.Normal;
        Dock();
        Activate();
        SearchBox.Focus();
        SearchBox.SelectAll();
    }

    void TogglePanel()
    {
        // A dialog is open: the panel itself cannot take input.
        if (!ComponentDispatcher.IsThreadModal)
        {
            if (IsActive) WindowState = WindowState.Minimized;
            else ShowPanel();
        }
    }

    void UseHotKey()
    {
        if (!_hotKey!.Use(_settings.HotKey))
            ShowToast(App.Text("HotKeyTaken", GlobalHotKey.Label(_settings.HotKey)));
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (Keyboard.Modifiers != ModifierKeys.Control) return;
        switch (e.Key)
        {
            case Key.N: Add(); break;
            case Key.F: SearchBox.Focus(); SearchBox.SelectAll(); break;
            case Key.Z when _undo is not null && !SearchBox.IsKeyboardFocused: Undo(); break;
            default: return;
        }
        e.Handled = true;
    }

    void OnClose(object sender, RoutedEventArgs e) => Close();
    void OnMinimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    void OnSwitchSide(object sender, RoutedEventArgs e)
    {
        ChangeSettings(_settings with { Side = _settings.Side == DockSide.Right ? DockSide.Left : DockSide.Right });
        Dock();
    }

    void OnSwitchLanguage(object sender, RoutedEventArgs e)
    {
        ChangeSettings(_settings with { Language = _settings.Language == ReplyLanguage.Ar ? ReplyLanguage.En : ReplyLanguage.Ar });
        App.ApplyLanguage(_settings.Language);
        (_category, _favoritesOnly) = (null, false);
        SearchBox.Clear();
        HideToast();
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
            if (hotKeyChanged) UseHotKey();
        }
        RefreshAll(); // an import may have added replies even when the dialog was cancelled
    }

    // List --------------------------------------------------------------------------------------

    void RefreshAll()
    {
        Title = PanelTitle.Text = _settings.Language == ReplyLanguage.Ar ? _settings.TitleAr : _settings.TitleEn;
        RefreshChips();
        RefreshList();
    }

    void RefreshChips()
    {
        var categories = ReplySearch.Categories(_library.All, _settings.Language);
        if (_category is not null && !categories.Contains(_category)) _category = null;

        Chips.Children.Clear();
        AddChip(App.Text("All"), null, false);
        AddChip(App.Text("Favorites"), null, true);
        foreach (var category in categories) AddChip(category, category, false);

        void AddChip(string label, string? category, bool favorites)
        {
            var chip = new RadioButton
            {
                Content = label,
                Style = (Style)FindResource("Chip"),
                IsChecked = _category == category && _favoritesOnly == favorites,
            };
            chip.Checked += (_, _) =>
            {
                (_category, _favoritesOnly) = (category, favorites);
                RefreshList();
            };
            Chips.Children.Add(chip);
        }
    }

    void RefreshList(Guid? select = null)
    {
        var rows = ReplySearch
            .Filter(_library.All, new(_settings.Language, SearchBox.Text, _category, _favoritesOnly))
            .Select(r => new ReplyRow(r)).ToList();
        List.ItemsSource = rows;
        EmptyMessage.Text = rows.Count > 0 ? ""
            : App.Text(_library.All.Any(r => r.Language == _settings.Language) ? "EmptySearch" : "EmptyLibrary");
        if (select is { } id) FocusRow(rows.FindIndex(r => r.Reply.Id == id));
    }

    void FocusRow(int index)
    {
        if (index < 0 || index >= List.Items.Count) return;
        List.SelectedIndex = index;
        List.ScrollIntoView(List.SelectedItem);
        List.UpdateLayout();
        (List.ItemContainerGenerator.ContainerFromIndex(index) as ListBoxItem)?.Focus();
    }

    void OnSearchChanged(object sender, TextChangedEventArgs e)
    {
        SearchHint.Visibility = SearchBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        RefreshList();
    }

    void OnSearchKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Enter when List.Items.Count > 0: Insert(((ReplyRow)List.Items[0]).Reply); break;
            case Key.Down: FocusRow(0); break;
            case Key.Escape when SearchBox.Text.Length > 0: SearchBox.Clear(); break;
            case Key.Escape: WindowState = WindowState.Minimized; break;
            default: return;
        }
        e.Handled = true;
    }

    void OnListKeyDown(object sender, KeyEventArgs e)
    {
        if (List.SelectedItem is not ReplyRow { Reply: var reply } || e.OriginalSource is ButtonBase) return;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        var alt = Keyboard.Modifiers == ModifierKeys.Alt;
        switch (key)
        {
            case Key.Enter: Insert(reply); break;
            case Key.F2: Edit(reply); break;
            case Key.Delete: Delete(reply); break;
            case Key.Up when alt: Move(reply, -1); break;
            case Key.Down when alt: Move(reply, +1); break;
            case Key.Up when List.SelectedIndex == 0: SearchBox.Focus(); break;
            case Key.Escape: SearchBox.Focus(); break;
            default: return;
        }
        e.Handled = true;
    }

    void OnRowClick(object sender, MouseButtonEventArgs e)
    {
        // The star and options buttons live inside the row and have their own actions.
        for (var node = e.OriginalSource as DependencyObject; node is not null && node != sender; node = VisualTreeHelper.GetParent(node))
            if (node is ButtonBase) return;
        Insert(ReplyOf(sender));
    }

    void OnRowRightClick(object sender, MouseButtonEventArgs e) => OpenMenu(ReplyOf(sender), (UIElement)sender, PlacementMode.MousePoint);
    void OnMore(object sender, RoutedEventArgs e) => OpenMenu(ReplyOf(sender), (UIElement)sender, PlacementMode.Bottom);

    void OnToggleFavorite(object sender, RoutedEventArgs e)
    {
        var reply = ReplyOf(sender);
        _library.Update(reply with { IsFavorite = !reply.IsFavorite });
        SaveReplies();
        RefreshList();
    }

    static Reply ReplyOf(object sender) => ((ReplyRow)((FrameworkElement)sender).DataContext).Reply;

    void OpenMenu(Reply reply, UIElement target, PlacementMode placement)
    {
        var menu = new ContextMenu { PlacementTarget = target, Placement = placement };
        Item("Edit", "F2", () => Edit(reply));
        Item("Copy", "", () => Copy(reply));
        Item("MoveUp", "Alt+↑", () => Move(reply, -1), Neighbour(reply, -1) is not null);
        Item("MoveDown", "Alt+↓", () => Move(reply, +1), Neighbour(reply, +1) is not null);
        Item("Delete", "Del", () => Delete(reply));
        menu.IsOpen = true;

        void Item(string key, string gesture, Action action, bool enabled = true)
        {
            var item = new MenuItem { Header = App.Text(key), InputGestureText = gesture, IsEnabled = enabled };
            item.Click += (_, _) => action();
            menu.Items.Add(item);
        }
    }

    // Reply actions -----------------------------------------------------------------------------

    async void Insert(Reply reply)
    {
        if (_inserting) return;
        _inserting = true;
        try
        {
            var target = _tracker.Target;
            var text = reply.Body;
            if (TemplateFields.Extract(text) is { Count: > 0 } fields)
            {
                var dialog = new FieldsWindow(reply, fields) { Owner = this };
                if (dialog.ShowDialog() != true) return;
                text = dialog.Result;
            }
            ShowToast(await InsertionService.InsertAsync(target, text) switch
            {
                InsertOutcome.Inserted => App.Text("Inserted", reply.Title),
                InsertOutcome.CopiedOnly => App.Text("CopiedInstead"),
                _ => App.Text("ClipboardBusy"),
            });
        }
        finally { _inserting = false; }
    }

    async void Copy(Reply reply) =>
        ShowToast(App.Text(await InsertionService.CopyAsync(reply.Body) ? "Copied" : "ClipboardBusy"));

    void OnAdd(object sender, RoutedEventArgs e) => Add();

    void Add() => OpenEditor(new Reply { Language = _settings.Language, Category = _category ?? "" }, isNew: true);
    void Edit(Reply reply) => OpenEditor(reply, isNew: false);

    void OpenEditor(Reply reply, bool isNew)
    {
        var dialog = new EditorWindow(reply, _library, isNew) { Owner = this };
        if (dialog.ShowDialog() != true) return;
        if (isNew) _library.Add(dialog.Result);
        else _library.Update(dialog.Result);
        SaveReplies();
        RefreshChips();
        RefreshList(dialog.Result.Id);
    }

    void Delete(Reply reply)
    {
        var index = List.SelectedIndex;
        _undo = _library.Remove(reply.Id);
        SaveReplies();
        RefreshChips();
        RefreshList();
        FocusRow(Math.Min(index, List.Items.Count - 1));
        ShowToast(App.Text("Deleted", reply.Title), canUndo: true);
    }

    void OnUndo(object sender, RoutedEventArgs e) => Undo();

    void Undo()
    {
        if (_undo is not { } removed) return;
        _library.Restore(removed);
        HideToast();
        SaveReplies();
        RefreshChips();
        RefreshList(removed.Reply.Id);
    }

    /// <summary>The reply shown next to this one. Favourites stay above the rest, so the two groups do not mix.</summary>
    Reply? Neighbour(Reply reply, int step)
    {
        var rows = (List<ReplyRow>)List.ItemsSource;
        var index = rows.FindIndex(r => r.Reply.Id == reply.Id) + step;
        return index >= 0 && index < rows.Count && rows[index].IsFavorite == reply.IsFavorite && SearchBox.Text.Length == 0
            ? rows[index].Reply : null;
    }

    void Move(Reply reply, int step)
    {
        if (Neighbour(reply, step) is not { } other) return;
        _library.Swap(reply.Id, other.Id);
        SaveReplies();
        RefreshList(reply.Id);
    }

    // Saving and messages -----------------------------------------------------------------------

    void SaveReplies() => TrySave(() => _replyStore.Save(_library.All));

    void ChangeSettings(AppSettings settings)
    {
        _settings = settings;
        TrySave(() => _settingsStore.Save(settings));
    }

    void TrySave(Action save)
    {
        try { save(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Not a toast: the next one would replace it, and this must not go unnoticed.
            MessageBox.Show(App.Text("SaveFailed", e.Message), Title, MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    void ShowToast(string text, bool canUndo = false)
    {
        if (!canUndo) _undo = null;
        ToastText.Text = text;
        ToastUndo.Visibility = canUndo ? Visibility.Visible : Visibility.Collapsed;
        Toast.Visibility = Visibility.Visible;
        _toastTimer.Stop();
        _toastTimer.Start();
    }

    void HideToast()
    {
        _toastTimer.Stop();
        _undo = null;
        Toast.Visibility = Visibility.Collapsed;
    }
}
