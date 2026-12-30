using System.Xml.Linq;

namespace AutoReplyTyper.Core;

/// <summary>Reads the one-file-per-reply XML format of version 1.</summary>
public static class LegacyXmlImporter
{
    /// <summary>Imports <c>AR\*.xml</c> and <c>EN\*.xml</c>, oldest first as version 1 displayed them.</summary>
    public static ImportResult ImportFolder(string folder)
    {
        var files = new[] { "AR", "EN" }
            .Select(name => new DirectoryInfo(Path.Combine(folder, name)))
            .Where(directory => directory.Exists)
            .SelectMany(directory => directory.GetFiles("*.xml").OrderBy(f => f.CreationTimeUtc).ThenBy(f => f.Name))
            .Select(file => file.FullName);
        return ReplyFile.Import(files);
    }

    public static Reply Read(string path)
    {
        // Opened as a stream because XDocument.Load treats a path as a URI and decodes sequences such as %41.
        using var stream = File.OpenRead(path);
        var root = XDocument.Load(stream, LoadOptions.PreserveWhitespace).Root!;

        var folderName = Path.GetFileName(Path.GetDirectoryName(path));
        var language = (Value("Language") ?? folderName)?.Trim();
        return new Reply
        {
            Title = (Value("DisplayName") ?? Value("Name") ?? Path.GetFileNameWithoutExtension(path)).Trim(),
            Body = Value("Tag") ?? throw new InvalidDataException("The reply has no text."),
            Language = string.Equals(language, "EN", StringComparison.OrdinalIgnoreCase) ? ReplyLanguage.En : ReplyLanguage.Ar,
        };

        string? Value(string name) =>
            root.Element(name)?.Value is { } value && !string.IsNullOrWhiteSpace(value) ? value : null;
    }
}
