using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using AutoReplyTyper.Core;
using AutoReplyTyper.Services;
using Microsoft.Win32;

namespace AutoReplyTyper.Views;

/// <summary>Settings take effect on Save. An import takes effect at once.</summary>
public partial class SettingsWindow : DialogWindow
{
    readonly ReplyLibrary _library;
    readonly Action _saveLibrary;

    /// <summary>The settings as chosen. Only meaningful when the dialog returned true.</summary>
    public AppSettings Result { get; private set; }

    public SettingsWindow(AppSettings settings, ReplyLibrary library, Action saveLibrary)
    {
        (Result, _library, _saveLibrary) = (settings, library, saveLibrary);
        InitializeComponent();
        TitleBox.Text = settings.Title;
        AddChoices(Themes, settings.Theme, theme => App.Text("Theme" + theme), theme => Result = Result with { Theme = theme });
        AddChoices(HotKeys, settings.HotKey, GlobalHotKey.Label, hotKey => Result = Result with { HotKey = hotKey });
        Loaded += (_, _) => TitleBox.Focus();
    }

    /// <summary>Adds one chip for each value of the enum.</summary>
    void AddChoices<T>(Panel panel, T current, Func<T, string> label, Action<T> choose) where T : struct, Enum
    {
        foreach (var value in Enum.GetValues<T>())
        {
            var chip = new RadioButton
            {
                Style = (Style)FindResource("Chip"),
                GroupName = typeof(T).Name,
                Content = label(value),
                IsChecked = value.Equals(current),
            };
            chip.Checked += (_, _) => choose(value);
            panel.Children.Add(chip);
        }
    }

    void OnSave(object sender, RoutedEventArgs e)
    {
        if (TitleBox.Text.Trim() is { Length: > 0 } title) Result = Result.WithTitle(title);
        DialogResult = true;
    }

    // Saved replies -----------------------------------------------------------------------------

    void OnImport(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Multiselect = true, Filter = "JSON, XML|*.json;*.xml" };
        if (dialog.ShowDialog(this) != true) return;

        var imported = ReplyFile.Import(dialog.FileNames);
        var merged = _library.Merge(imported.Replies);
        if (merged.Added > 0) _saveLibrary();
        DataNote.Text = App.Text("ImportResult", merged.Added, merged.Skipped, imported.Failed);
    }

    void OnExport(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { FileName = $"replies-{DateTime.Now:yyyy-MM-dd}.json", Filter = "JSON|*.json" };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            ReplyFile.Export(dialog.FileName, _library.All);
            DataNote.Text = App.Text("ExportDone");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            DataNote.Text = App.Text("SaveFailed", error.Message);
        }
    }

    void OnOpenFolder(object sender, RoutedEventArgs e)
    {
        if (Directory.Exists(App.DataFolder))
            Process.Start(new ProcessStartInfo(App.DataFolder) { UseShellExecute = true });
    }
}
