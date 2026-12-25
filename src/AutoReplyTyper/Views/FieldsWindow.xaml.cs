using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using AutoReplyTyper.Core;

namespace AutoReplyTyper.Views;

public partial class FieldsWindow : DialogWindow
{
    readonly Reply _reply;
    readonly Dictionary<string, string> _values = [];

    public string Result => TemplateFields.Fill(_reply.Body, _values);

    public FieldsWindow(Reply reply, IReadOnlyList<string> fields)
    {
        _reply = reply;
        InitializeComponent();
        foreach (var field in fields)
        {
            var box = new TextBox();
            AutomationProperties.SetName(box, field);
            box.TextChanged += (_, _) =>
            {
                _values[field] = box.Text;
                PreviewText.Text = Result;
            };
            Fields.Children.Add(new TextBlock { Text = field, Style = (Style)FindResource("FieldLabel") });
            Fields.Children.Add(box);
        }
        PreviewText.Text = Result;
        Loaded += (_, _) => Fields.Children[1].Focus();
    }

    void OnInsert(object sender, RoutedEventArgs e) => DialogResult = true;
}
