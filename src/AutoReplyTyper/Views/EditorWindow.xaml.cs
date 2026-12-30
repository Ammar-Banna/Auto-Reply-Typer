using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AutoReplyTyper.Core;

namespace AutoReplyTyper.Views;

/// <summary>Adds or edits one reply.</summary>
public partial class EditorWindow : DialogWindow
{
    readonly Reply _original;
    readonly ReplyLibrary _library;

    /// <summary>The reply as saved. Only meaningful when the dialog returned true.</summary>
    public Reply Result { get; private set; }

    public EditorWindow(Reply reply, ReplyLibrary library, bool isNew)
    {
        // Compare and store with \n; the text box works with \r\n.
        _original = reply with { Body = reply.Body.ReplaceLineEndings("\n") };
        (_library, Result) = (library, reply);
        InitializeComponent();

        Title = App.Text(isNew ? "AddReply" : "EditReply");
        TitleBox.Text = reply.Title;
        BodyBox.Text = reply.Body;
        (reply.Language == ReplyLanguage.Ar ? ArabicChip : EnglishChip).IsChecked = true;
        Loaded += (_, _) => TitleBox.Focus();
    }

    ReplyLanguage SelectedLanguage => EnglishChip.IsChecked == true ? ReplyLanguage.En : ReplyLanguage.Ar;

    /// <summary>What the dialog contains right now.</summary>
    Reply Draft => _original with
    {
        Title = TitleBox.Text.Trim(),
        Body = BodyBox.Text.ReplaceLineEndings("\n"),
        Language = SelectedLanguage,
    };

    // Reacting to input -------------------------------------------------------------------------

    void OnTitleChanged(object sender, TextChangedEventArgs e) => WarnAboutSameTitle();

    void OnLanguageChanged(object sender, RoutedEventArgs e)
    {
        TitleBox.FlowDirection = BodyBox.FlowDirection =
            SelectedLanguage == ReplyLanguage.Ar ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        WarnAboutSameTitle();
    }

    void WarnAboutSameTitle()
    {
        var exists = Draft.Title.Length > 0 && _library.HasTitle(SelectedLanguage, Draft.Title, except: _original.Id);
        SameTitleNote.Visibility = exists ? Visibility.Visible : Visibility.Collapsed;
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        switch (e.Key)
        {
            case Key.Escape when FieldsPopup.IsOpen: FieldsHelp.IsChecked = false; break; // the help only, not the dialog
            case Key.Enter when Keyboard.Modifiers == ModifierKeys.Control: Save(); break;
            default: return;
        }
        e.Handled = true;
    }

    // Clicking the icon while the help is open first closes the popup; without this the same click would reopen it.
    void OnHelpOpened(object? sender, EventArgs e) => FieldsHelp.IsHitTestVisible = false;
    void OnHelpClosed(object? sender, EventArgs e) => Dispatcher.BeginInvoke(() => FieldsHelp.IsHitTestVisible = true);

    // Saving and closing ------------------------------------------------------------------------

    void OnSave(object sender, RoutedEventArgs e) => Save();

    void Save()
    {
        var draft = Draft;
        if (draft.Title.Length == 0) Reject("TitleRequired", TitleBox);
        else if (string.IsNullOrWhiteSpace(draft.Body)) Reject("BodyRequired", BodyBox);
        else
        {
            Result = draft;
            DialogResult = true;
        }
    }

    void Reject(string messageKey, TextBox field)
    {
        ErrorText.Text = App.Text(messageKey);
        ErrorText.Visibility = Visibility.Visible;
        field.Focus();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        var hasChanges = DialogResult != true && Draft != _original;
        if (hasChanges && !Alert.Confirm(App.Text("DiscardChanges"))) e.Cancel = true;
    }
}
