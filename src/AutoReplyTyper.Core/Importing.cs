using System.Text.Json;
using System.Xml;
using System.Xml.Linq;

namespace AutoReplyTyper.Core;

public sealed record ImportResult(IReadOnlyList<Reply> Replies, int Failed);

/// <summary>Reads the one-file-per-reply XML format of version 1.</summary>
public static class LegacyXmlImporter
{
    /// <summary>Imports <c>AR\*.xml</c> and <c>EN\*.xml</c>, oldest first as version 1 displayed them.</summary>
    public static ImportResult ImportFolder(string folder)
    {
        var files = new[] { "AR", "EN" }
            .Select(name => new DirectoryInfo(Path.Combine(folder, name)))
            .Where(d => d.Exists)
            .SelectMany(d => d.GetFiles("*.xml").OrderBy(f => f.CreationTimeUtc).ThenBy(f => f.Name))
            .Select(f => f.FullName);
        return ReplyFile.Import(files);
    }

    public static Reply Read(string path)
    {
        var root = XDocument.Load(path, LoadOptions.PreserveWhitespace).Root!;
        string? Value(string name) => root.Element(name)?.Value is { } v && !string.IsNullOrWhiteSpace(v) ? v : null;

        var language = Value("Language") ?? Path.GetFileName(Path.GetDirectoryName(path));
        return new Reply
        {
            Title = (Value("DisplayName") ?? Value("Name") ?? Path.GetFileNameWithoutExtension(path)).Trim(),
            Body = Value("Tag") ?? throw new InvalidDataException("The reply has no text."),
            Language = string.Equals(language?.Trim(), "EN", StringComparison.OrdinalIgnoreCase) ? ReplyLanguage.En : ReplyLanguage.Ar,
        };
    }
}

public static class ReplyFile
{
    public static void Export(string path, IEnumerable<Reply> replies) =>
        new JsonFile<ReplyDocument>(path).Export(new() { Replies = [.. replies] });

    /// <summary>Imports exported JSON files and version 1 XML files. Unreadable files are counted, not thrown.</summary>
    public static ImportResult Import(IEnumerable<string> paths)
    {
        var replies = new List<Reply>();
        var failed = 0;
        foreach (var path in paths)
        {
            try
            {
                if (Path.GetExtension(path).Equals(".xml", StringComparison.OrdinalIgnoreCase))
                    replies.Add(LegacyXmlImporter.Read(path));
                else
                    replies.AddRange(JsonFile<ReplyDocument>.Read(path).Clean());
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or XmlException or InvalidDataException)
            {
                failed++;
            }
        }
        return new(replies, failed);
    }
}

public static class StarterReplies
{
    /// <summary>Replies from version 1 when present; examples for any language that has none.</summary>
    public static IReadOnlyList<Reply> ForFirstRun(string legacyFolder)
    {
        var old = LegacyXmlImporter.ImportFolder(legacyFolder).Replies;
        return [.. old, .. Examples().Where(e => old.All(r => r.Language != e.Language))];
    }

    static IReadOnlyList<Reply> Examples()
    {
        using var stream = typeof(StarterReplies).Assembly.GetManifestResourceStream("starter-replies.json")!;
        return JsonFile<ReplyDocument>.Read(stream).Clean();
    }
}
