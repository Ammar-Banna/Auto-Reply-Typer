using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using AutoReplyTyper.Core;
using AutoReplyTyper.Services;

namespace AutoReplyTyper.Views;

/// <summary>The list of replies and what can be done with each.</summary>
public partial class MainWindow
{
    bool _inserting;
    object? _pressedRow;
    int _menuDismissedAt; // timestamp of the mouse press that closed the options menu

    // Showing the list --------------------------------------------------------------------------

    void RefreshAll()
    {
        Title = PanelTitle.Text = _settings.Title;
        RefreshList();
    }

    void RefreshList()
    {
        var query = new ReplyQuery(_settings.Language, SearchBox.Text, FavoritesToggle.IsChecked == true);
        var rows = ReplySearch.Filter(_library.All, query).Select(reply => new ReplyRow(reply)).ToList();
        List.ItemsSource = rows;
        EmptyMessage.Text = rows.Count > 0 ? "" : App.Text(WhyEmpty(query));
    }

    string WhyEmpty(ReplyQuery query) =>
        _library.All.All(r => r.Language != query.Language) ? "EmptyLibrary"
        : query is { FavoritesOnly: true, Text: "" } ? "EmptyFavorites"
        : "EmptySearch";

    void ClearFilters()
    {
        FavoritesToggle.IsChecked = false;
        SearchBox.Clear();
    }

    /// <summary>Refreshes the list and selects the reply, clearing the search if it would hide it.</summary>
    void Reveal(Reply reply)
    {
        RefreshList();
        if (IndexOf(reply) < 0 && reply.Language == _settings.Language)
        {
            ClearFilters();
            RefreshList();
        }
        FocusRow(IndexOf(reply));
    }

    List<ReplyRow> Rows => (List<ReplyRow>)List.ItemsSource;
    int IndexOf(Reply reply) => Rows.FindIndex(row => row.Reply.Id == reply.Id);

    void FocusRow(int index)
    {
        if (index < 0 || index >= List.Items.Count) return;
        List.SelectedIndex = index;
        List.ScrollIntoView(List.SelectedItem);
        List.UpdateLayout();
        (List.ItemContainerGenerator.ContainerFromIndex(index) as ListBoxItem)?.Focus();
    }

    // Search box --------------------------------------------------------------------------------

    void OnFavoritesOnly(object sender, RoutedEventArgs e) => RefreshList();

    void OnSearchChanged(object sender, TextChangedEventArgs e)
    {
        SearchHint.Visibility = SearchBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        RefreshList();
    }

    void OnSearchKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Enter when Rows.Count > 0: Insert(Rows[0].Reply); break;
            case Key.Down: FocusRow(0); break;
            case Key.Escape when SearchBox.Text.Length > 0: SearchBox.Clear(); break;
            case Key.Escape: HidePanel(); break;
            default: return;
        }
        e.Handled = true;
    }

    // Rows --------------------------------------------------------------------------------------

    static Reply ReplyOf(object row) => ((ReplyRow)((FrameworkElement)row).DataContext).Reply;

    void OnRowPressed(object sender, MouseButtonEventArgs e) =>
        // The press that closes the options menu reaches the row below it as well, and must not insert it.
        _pressedRow = e.Timestamp == _menuDismissedAt ? null : sender;

    void OnRowClick(object sender, MouseButtonEventArgs e)
    {
        var wasPressed = _pressedRow == sender;
        _pressedRow = null;
        if (wasPressed && !IsInsideButton(e.OriginalSource, sender)) Insert(ReplyOf(sender));
    }

    /// <summary>The star and options buttons live inside the row and have their own actions.</summary>
    static bool IsInsideButton(object source, object row)
    {
        for (var node = source as DependencyObject; node is not null && node != row; node = VisualTreeHelper.GetParent(node))
            if (node is ButtonBase) return true;
        return false;
    }

    void OnStar(object sender, RoutedEventArgs e) => ToggleFavorite(ReplyOf(sender));

    void OnListKeyDown(object sender, KeyEventArgs e)
    {
        if (List.SelectedItem is not ReplyRow { Reply: var reply } || e.OriginalSource is ButtonBase) return;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        switch (Keyboard.Modifiers, key)
        {
            case (_, Key.Enter): Insert(reply); break;
            case (_, Key.F2): Edit(reply); break;
            case (_, Key.Delete): Delete(reply); break;
            case (ModifierKeys.Control, Key.C): Copy(reply); break;
            case (ModifierKeys.Control, Key.D): ToggleFavorite(reply); FocusRow(IndexOf(reply)); break;
            case (ModifierKeys.Alt, Key.Up): Move(reply, -1); break;
            case (ModifierKeys.Alt, Key.Down): Move(reply, +1); break;
            case (_, Key.Up) when List.SelectedIndex == 0: SearchBox.Focus(); break;
            case (_, Key.Escape): SearchBox.Focus(); break;
            default: return;
        }
        e.Handled = true;
    }

    // Options menu ------------------------------------------------------------------------------

    void OnMore(object sender, RoutedEventArgs e) => OpenMenu(ReplyOf(sender), (UIElement)sender, PlacementMode.Bottom);

    /// <summary>Right click, the menu key or Shift+F10.</summary>
    void OnRowMenu(object sender, ContextMenuEventArgs e)
    {
        var byKeyboard = e.CursorLeft < 0;
        OpenMenu(ReplyOf(sender), (UIElement)sender, byKeyboard ? PlacementMode.Bottom : PlacementMode.MousePoint);
        e.Handled = true;
    }

    void OpenMenu(Reply reply, UIElement target, PlacementMode placement)
    {
        var menu = new ContextMenu { PlacementTarget = target, Placement = placement };
        AddItem("Edit", "F2", () => Edit(reply));
        AddItem("Copy", "Ctrl+C", () => Copy(reply));
        AddItem(reply.IsFavorite ? "RemoveFavorite" : "AddFavorite", "Ctrl+D", () => ToggleFavorite(reply));
        AddItem("MoveUp", "Alt+↑", () => Move(reply, -1), Neighbour(reply, -1) is not null);
        AddItem("MoveDown", "Alt+↓", () => Move(reply, +1), Neighbour(reply, +1) is not null);
        AddItem("Delete", "Del", () => Delete(reply));
        Mouse.AddPreviewMouseDownOutsideCapturedElementHandler(menu, (_, e) => _menuDismissedAt = e.Timestamp);
        menu.IsOpen = true;

        void AddItem(string textKey, string shortcut, Action action, bool enabled = true)
        {
            var item = new MenuItem { Header = App.Text(textKey), InputGestureText = shortcut, IsEnabled = enabled };
            item.Click += (_, _) => action();
            menu.Items.Add(item);
        }
    }

    // Actions -----------------------------------------------------------------------------------

    async void Insert(Reply reply)
    {
        if (_inserting) return;
        _inserting = true;
        try
        {
            var target = _tracker.Target; // before a dialog of ours takes the foreground
            if (FillFields(reply) is not { } text) return;
            Toast.Show(await InsertionService.InsertAsync(target, text) switch
            {
                InsertOutcome.Inserted => App.Text("Inserted", reply.Title),
                InsertOutcome.CopiedOnly => App.Text("CopiedInstead"),
                _ => App.Text("ClipboardBusy"),
            });
        }
        finally { _inserting = false; }
    }

    /// <summary>The text to insert, or null when the user cancelled.</summary>
    string? FillFields(Reply reply)
    {
        var fields = TemplateFields.Extract(reply.Body);
        if (fields.Count == 0) return reply.Body;
        var dialog = new FieldsWindow(reply, fields) { Owner = this };
        return dialog.ShowDialog() == true ? dialog.Result : null;
    }

    async void Copy(Reply reply) =>
        Toast.Show(App.Text(await ClipboardService.CopyAsync(reply.Body) ? "Copied" : "ClipboardBusy"));

    void OnAdd(object sender, RoutedEventArgs e) => Add();

    void Add()
    {
        if (OpenEditor(new Reply { Language = _settings.Language }, isNew: true) is not { } reply) return;
        _library.Add(reply);
        ShowSaved(reply);
    }

    void Edit(Reply original)
    {
        if (OpenEditor(original, isNew: false) is not { } reply) return;
        _library.Update(reply);
        ShowSaved(reply);
    }

    /// <summary>The edited reply, or null when the user cancelled.</summary>
    Reply? OpenEditor(Reply reply, bool isNew)
    {
        var dialog = new EditorWindow(reply, _library, isNew) { Owner = this };
        return dialog.ShowDialog() == true ? dialog.Result : null;
    }

    void ShowSaved(Reply reply)
    {
        SaveReplies();
        Toast.Hide(); // it could cover the row we are about to show
        Reveal(reply);
        if (reply.Language != _settings.Language) Toast.Show(App.Text("SavedInOtherLanguage"));
    }

    void ToggleFavorite(Reply reply)
    {
        _library.Update(reply with { IsFavorite = !reply.IsFavorite });
        SaveReplies();
        RefreshList();
    }

    void Delete(Reply reply)
    {
        var index = IndexOf(reply);
        if (_library.Remove(reply.Id) is not { } removed) return;
        SaveReplies();
        RefreshList();
        FocusRow(Math.Min(index, Rows.Count - 1));
        Toast.Show(App.Text("Deleted", reply.Title), undo: () =>
        {
            _library.Restore(removed);
            SaveReplies();
            Reveal(reply);
        });
    }

    void Move(Reply reply, int step)
    {
        if (Neighbour(reply, step) is not { } other) return;
        _library.Swap(reply.Id, other.Id);
        SaveReplies();
        Reveal(reply);
    }

    /// <summary>
    /// The reply shown next to this one, or null when they cannot trade places: favourites stay above
    /// the rest, and search results are not in library order.
    /// </summary>
    Reply? Neighbour(Reply reply, int step)
    {
        var index = IndexOf(reply) + step;
        if (index < 0 || index >= Rows.Count || SearchBox.Text.Length > 0) return null;
        return Rows[index].IsFavorite == reply.IsFavorite ? Rows[index].Reply : null;
    }
}
