using AutoReplyTyper.Core;

namespace AutoReplyTyper.Views;

/// <summary>What one row of the list shows.</summary>
sealed record ReplyRow(Reply Reply)
{
    public string Title => Reply.Title;
    public string Preview { get; } = TextPreview.OneLine(Reply.Body);
    public string Tooltip => TextPreview.Shorten(Reply.Body, 600);
    public bool IsFavorite => Reply.IsFavorite;
}
