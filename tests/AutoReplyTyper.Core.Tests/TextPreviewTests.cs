using AutoReplyTyper.Core;

namespace AutoReplyTyper.Core.Tests;

public class TextPreviewTests
{
    [Fact]
    public void A_long_reply_stays_on_one_line()
    {
        var body = string.Join("\n", Enumerable.Repeat("كلمة", 100));
        Assert.DoesNotContain('\n', TextPreview.OneLine(body));
        Assert.StartsWith("كلمة كلمة", TextPreview.OneLine(body));
    }

    [Fact]
    public void An_emoji_is_not_cut_in_half()
    {
        Assert.Equal("a…", TextPreview.Shorten("a👍b", 2));
        Assert.Equal("a👍…", TextPreview.Shorten("a👍b", 3));
        Assert.Equal("a👍b", TextPreview.Shorten("a👍b", 4));
    }
}
