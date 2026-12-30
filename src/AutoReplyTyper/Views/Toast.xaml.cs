using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace AutoReplyTyper.Views;

/// <summary>A short message that goes away by itself, with an optional undo button.</summary>
public partial class Toast : UserControl
{
    readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(7) };
    Action? _undo;

    public Toast()
    {
        InitializeComponent();
        _timer.Tick += (_, _) => Hide();
    }

    public bool CanUndo => _undo is not null;

    public void Show(string text, Action? undo = null)
    {
        _undo = undo;
        Message.Text = text;
        UndoButton.Visibility = CanUndo ? Visibility.Visible : Visibility.Collapsed;
        Visibility = Visibility.Visible;
        _timer.Stop();
        _timer.Start();
    }

    public void Hide()
    {
        _timer.Stop();
        _undo = null;
        Visibility = Visibility.Collapsed;
    }

    public void Undo()
    {
        var undo = _undo;
        Hide();
        undo?.Invoke();
    }

    void OnUndo(object sender, RoutedEventArgs e) => Undo();
}
