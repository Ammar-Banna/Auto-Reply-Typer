namespace AutoReplyTyper.Core;

/// <summary>What a new user starts with.</summary>
public static class StarterReplies
{
    /// <summary>Replies from version 1 when present; examples for any language that has none.</summary>
    public static ImportResult ForFirstRun(string legacyFolder)
    {
        var old = LegacyXmlImporter.ImportFolder(legacyFolder);
        var examples = Examples().Where(example => old.Replies.All(r => r.Language != example.Language));
        return old with { Replies = [.. old.Replies, .. examples] };
    }

    static IReadOnlyList<Reply> Examples()
    {
        using var stream = typeof(StarterReplies).Assembly.GetManifestResourceStream("starter-replies.json")!;
        return JsonFile<ReplyDocument>.Read(stream).Clean();
    }
}
