using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using AutoReplyTyper.Core;
using AutoReplyTyper.Services;
using Microsoft.Win32;

namespace AutoReplyTyper.Views;

public partial class SettingsWindow : DialogWindow
{
    readonly ReplyLibrary _library;
    readonly Action _saveLibrary;

    public AppSettings Result { get; private set; }

    public SettingsWindow(AppSettings settings, ReplyLibrary library, Action saveLibrary)
    {
        (Result, _library, _saveLibrary) = (settings, library, saveLibrary);
        InitializeComponent();
        TitleBox.Text = settings.Language == ReplyLanguage.Ar ? settings.TitleAr : settings.TitleEn;
        AddChoices(Themes, settings.Theme, t => App.Text("Theme" + t), t => Result = Result with { Theme = t });
        AddChoices(HotKeys, settings.HotKey, GlobalHotKey.Label, k => Result = Result with { HotKey = k });
        Loaded += (_, _) => TitleBox.Focus();
    }

    void AddChoices<T>(Panel panel, T current, Func<T, string> label, Action<T> choose) where T : struct, Enum
    {
        foreach (var value in Enum.GetValues<T>())
        {
            var chip = new RadioButton { Content = label(value), GroupName = typeof(T).Name, Style = (Style)FindResource("Chip"), IsChecked = value.Equals(current) };
            chip.Checked += (_, _) => choose(value);
            panel.Children.Add(chip);
        }
    }

    void OnSave(object sender, RoutedEventArgs e)
    {
        if (TitleBox.Text.Trim() is { Length: > 0 } title)
            Result = Result.Language == ReplyLanguage.Ar ? Result with { TitleAr = title } : Result with { TitleEn = title };
        DialogResult = true;
    }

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

    void OnOpenFolder(object sender, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo(App.DataFolder) { UseShellExecute = true });
}
