namespace AutoReplyTyper.Core;

public sealed class ReplyStore(string directory)
{
    readonly JsonFile<ReplyDocument> _file = new(Path.Combine(directory, "replies.json"));

    public bool Exists => _file.Exists;

    public LoadResult<IReadOnlyList<Reply>> Load()
    {
        var loaded = _file.Load();
        return new(loaded.Value.Clean(), loaded.Status);
    }

    public void Save(IEnumerable<Reply> replies) => _file.Save(new() { Replies = [.. replies] });
}
