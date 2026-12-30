using System.Windows;

namespace AutoReplyTyper.Views;

/// <summary>Message boxes in the reading direction of the current language, on top of the active window.</summary>
static class Alert
{
    public static void Show(string text, MessageBoxImage icon) => Open(text, MessageBoxButton.OK, icon, MessageBoxResult.OK);

    public static bool Confirm(string question) =>
        Open(question, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;

    static MessageBoxResult Open(string text, MessageBoxButton buttons, MessageBoxImage icon, MessageBoxResult defaultResult)
    {
        const string title = "Auto Reply Typer";
        var options = (FlowDirection)Application.Current.FindResource("Direction") == FlowDirection.RightToLeft
            ? MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign
            : MessageBoxOptions.None;
        var owner = Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive)
            ?? Application.Current.MainWindow;
        return owner is { IsLoaded: true }
            ? MessageBox.Show(owner, text, title, buttons, icon, defaultResult, options)
            : MessageBox.Show(text, title, buttons, icon, defaultResult, options);
    }
}
