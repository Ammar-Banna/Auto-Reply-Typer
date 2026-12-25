using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AutoReplyTyper.Core;

namespace AutoReplyTyper.Views;

public partial class EditorWindow : DialogWindow
{
    readonly Reply _original;
    readonly ReplyLibrary _library;

    public Reply Result { get; private set; }

    public EditorWindow(Reply reply, ReplyLibrary library, bool isNew)
    {
        (_original, _library, Result) = (reply, library, reply);
        InitializeComponent();
        Title = App.Text(isNew ? "AddReply" : "EditReply");
        TitleBox.Text = reply.Title;
        BodyBox.Text = reply.Body;
        CategoryBox.Text = reply.Category;
        (reply.Language == ReplyLanguage.Ar ? ArabicChip : EnglishChip).IsChecked = true;
        Loaded += (_, _) => TitleBox.Focus();
    }

    Reply Current => _original with
    {
        Title = TitleBox.Text.Trim(),
        // Compare and store with \n; the text box works with \r\n.
        Body = BodyBox.Text.ReplaceLineEndings("\n"),
        Category = CategoryBox.Text.Trim(),
        Language = EnglishChip.IsChecked == true ? ReplyLanguage.En : ReplyLanguage.Ar,
    };

    void OnLanguageChanged(object sender, RoutedEventArgs e)
    {
        var language = Current.Language;
        TitleBox.FlowDirection = BodyBox.FlowDirection = CategoryBox.FlowDirection =
            language == ReplyLanguage.Ar ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

        Suggestions.Children.Clear();
        foreach (var category in ReplySearch.Categories(_library.All, language))
        {
            var chip = new Button { Content = category, Style = (Style)FindResource("SecondaryButton"), MinHeight = 28, Padding = new(10, 0, 10, 0), Margin = new(0, 0, 6, 6), FontSize = 13 };
            chip.Click += (_, _) => CategoryBox.Text = category;
            Suggestions.Children.Add(chip);
        }
        CheckTitle();
    }

    void OnTitleChanged(object sender, TextChangedEventArgs e) => CheckTitle();

    void CheckTitle()
    {
        var exists = TitleBox.Text.Trim().Length > 0 && _library.HasTitle(Current.Language, TitleBox.Text, _original.Id);
        TitleNote.Text = App.Text("TitleExists");
        TitleNote.Visibility = exists ? Visibility.Visible : Visibility.Collapsed;
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Key != Key.Enter || Keyboard.Modifiers != ModifierKeys.Control) return;
        e.Handled = true;
        Save();
    }

    void OnSave(object sender, RoutedEventArgs e) => Save();

    void Save()
    {
        var reply = Current;
        if (reply.Title.Length == 0) { Reject("TitleRequired", TitleBox); return; }
        if (string.IsNullOrWhiteSpace(reply.Body)) { Reject("BodyRequired", BodyBox); return; }
        Result = reply;
        DialogResult = true;
    }

    void Reject(string message, TextBox field)
    {
        ErrorText.Text = App.Text(message);
        ErrorText.Visibility = Visibility.Visible;
        field.Focus();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        var before = _original with { Body = _original.Body.ReplaceLineEndings("\n") };
        if (DialogResult == true || Current == before) return;
        var options = FlowDirection == FlowDirection.RightToLeft ? MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign : MessageBoxOptions.None;
        if (MessageBox.Show(this, App.Text("DiscardChanges"), Title, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No, options) != MessageBoxResult.Yes)
            e.Cancel = true;
    }
}
