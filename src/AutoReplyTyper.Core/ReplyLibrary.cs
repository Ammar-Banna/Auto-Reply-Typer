namespace AutoReplyTyper.Core;

public sealed record RemovedReply(Reply Reply, int Index);
public sealed record MergeResult(int Added, int Skipped);

/// <summary>The ordered collection of replies. Order in the list is the order on screen.</summary>
public sealed class ReplyLibrary(IEnumerable<Reply> replies)
{
    readonly List<Reply> _replies = [.. replies];

    public IReadOnlyList<Reply> All => _replies;

    public void Add(Reply reply) => _replies.Add(reply);

    public void Update(Reply reply)
    {
        var index = IndexOf(reply.Id);
        if (index >= 0) _replies[index] = reply;
    }

    public RemovedReply? Remove(Guid id)
    {
        var index = IndexOf(id);
        if (index < 0) return null;
        var removed = new RemovedReply(_replies[index], index);
        _replies.RemoveAt(index);
        return removed;
    }

    public void Restore(RemovedReply removed) =>
        _replies.Insert(Math.Min(removed.Index, _replies.Count), removed.Reply);

    public void Swap(Guid first, Guid second)
    {
        var (a, b) = (IndexOf(first), IndexOf(second));
        if (a >= 0 && b >= 0) (_replies[a], _replies[b]) = (_replies[b], _replies[a]);
    }

    public bool HasTitle(ReplyLanguage language, string title, Guid? except) =>
        _replies.Any(r => r.Language == language && r.Id != except
            && string.Equals(r.Title, title.Trim(), StringComparison.CurrentCultureIgnoreCase));

    public MergeResult Merge(IEnumerable<Reply> incoming)
    {
        int added = 0, skipped = 0;
        foreach (var reply in incoming)
        {
            if (_replies.Any(reply.HasSameContent)) { skipped++; continue; }
            _replies.Add(IndexOf(reply.Id) >= 0 ? reply with { Id = Guid.NewGuid() } : reply);
            added++;
        }
        return new(added, skipped);
    }

    int IndexOf(Guid id) => _replies.FindIndex(r => r.Id == id);
}
