using System.Text.Json;
using System.Xml;

namespace AutoReplyTyper.Core;

/// <param name="Failed">How many files could not be read.</param>
public sealed record ImportResult(IReadOnlyList<Reply> Replies, int Failed);

/// <summary>Files the user exports and imports.</summary>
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
            try { replies.AddRange(Read(path)); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or XmlException or InvalidDataException)
            {
                failed++;
            }
        }
        return new(replies, failed);
    }

    static IReadOnlyList<Reply> Read(string path)
    {
        if (Path.GetExtension(path).Equals(".xml", StringComparison.OrdinalIgnoreCase))
            return [LegacyXmlImporter.Read(path)];

        var document = JsonFile<ReplyDocument>.Read(path);
        return document.Replies is null
            ? throw new InvalidDataException("The file is not a list of replies.")
            : document.Clean();
    }
}
