namespace AutoReplyTyper.Core;

public enum ReplyLanguage { Ar, En }

public sealed record Reply
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Title { get; init; } = "";
    public string Body { get; init; } = "";
    public ReplyLanguage Language { get; init; }
    public string Category { get; init; } = "";
    public bool IsFavorite { get; init; }

    public bool HasSameContent(Reply other) =>
        Language == other.Language && Title == other.Title && Body == other.Body;
}
