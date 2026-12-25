namespace AutoReplyTyper.Core;

sealed record ReplyDocument
{
    public int Version { get; init; } = 1;
    public List<Reply?>? Replies { get; init; } = [];

    /// <summary>Drops entries with no usable content and repairs what a hand edit may have broken.</summary>
    public IReadOnlyList<Reply> Clean()
    {
        var seen = new HashSet<Guid> { Guid.Empty };
        return [.. (Replies ?? [])
            .Where(r => !string.IsNullOrWhiteSpace(r?.Title) && !string.IsNullOrWhiteSpace(r.Body))
            .Select(r => r! with { Category = r.Category ?? "", Id = seen.Add(r.Id) ? r.Id : Guid.NewGuid() })];
    }
}

public sealed class ReplyStore(string directory)
{
    readonly JsonFile<ReplyDocument> _file = new(Path.Combine(directory, "replies.json"));

    public LoadResult<IReadOnlyList<Reply>> Load()
    {
        var loaded = _file.Load();
        return new(loaded.Value.Clean(), loaded.Status);
    }

    public void Save(IEnumerable<Reply> replies) => _file.Save(new() { Replies = [.. replies] });
}
