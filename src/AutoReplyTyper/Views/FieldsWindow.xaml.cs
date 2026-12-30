using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using AutoReplyTyper.Core;

namespace AutoReplyTyper.Views;

/// <summary>Asks for the value of each <c>[field]</c> in a reply before it is inserted.</summary>
public partial class FieldsWindow : DialogWindow
{
    readonly Reply _reply;
    readonly Dictionary<string, string> _values = [];

    /// <summary>The reply text with the values filled in.</summary>
    public string Result => TemplateFields.Fill(_reply.Body, _values);

    public FieldsWindow(Reply reply, IReadOnlyList<string> fields)
    {
        _reply = reply;
        InitializeComponent();
        var boxes = fields.Select(AddField).ToList();
        PreviewText.Text = Result;
        Loaded += (_, _) => boxes[0].Focus();
    }

    TextBox AddField(string field)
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
        return box;
    }

    void OnInsert(object sender, RoutedEventArgs e) => DialogResult = true;
}
