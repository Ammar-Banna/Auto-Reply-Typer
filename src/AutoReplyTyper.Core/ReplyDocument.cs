namespace AutoReplyTyper.Core;

/// <summary>The content of <c>replies.json</c> and of exported files.</summary>
sealed record ReplyDocument
{
    public int Version { get; init; } = 1;
    public List<Reply?>? Replies { get; init; }

    /// <summary>Drops entries with no usable content and repairs what a hand edit may have broken.</summary>
    public IReadOnlyList<Reply> Clean()
    {
        var usedIds = new HashSet<Guid> { Guid.Empty };
        return [.. (Replies ?? [])
            .Where(r => !string.IsNullOrWhiteSpace(r?.Title) && !string.IsNullOrWhiteSpace(r.Body))
            .Select(r => r! with { Id = usedIds.Add(r.Id) ? r.Id : Guid.NewGuid(), Title = r.Title.Trim() })];
    }
}
