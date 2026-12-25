using System.Xml.Linq;

namespace AutoReplyTyper.Core.Tests;

public class ResourceTests
{
    static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";

    static string[] Keys(string file) =>
        [.. XDocument.Load(Path.Combine(AppContext.BaseDirectory, file)).Root!.Elements()
            .Select(e => (string)e.Attribute(X + "Key")!).Order(StringComparer.Ordinal)];

    [Theory]
    [InlineData("Strings/Strings.ar.xaml", "Strings/Strings.en.xaml")]
    [InlineData("Themes/Light.xaml", "Themes/Dark.xaml")]
    public void Paired_dictionaries_define_the_same_keys(string first, string second)
    {
        Assert.NotEmpty(Keys(first));
        Assert.Equal(Keys(first), Keys(second));
    }
}
