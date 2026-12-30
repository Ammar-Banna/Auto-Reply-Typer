using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AutoReplyTyper.Core;

public enum LoadStatus
{
    Ok,
    /// <summary>No file yet.</summary>
    Missing,
    /// <summary>The file was unusable; the previous version was loaded instead.</summary>
    RecoveredFromBackup,
    /// <summary>The file was unusable and there was no backup. It was set aside, not deleted.</summary>
    Lost,
}

public sealed record LoadResult<T>(T Value, LoadStatus Status);

/// <summary>A JSON file that is replaced atomically and keeps its previous version as <c>.bak</c>.</summary>
sealed class JsonFile<T>(string path) where T : class, new()
{
    static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // keep Arabic readable in the file
        Converters = { new ReplyJsonConverter(), new JsonStringEnumConverter() },
    };

    public bool Exists => File.Exists(path);
    string BackupPath => path + ".bak";

    public static T Read(string file) =>
        JsonSerializer.Deserialize<T>(File.ReadAllText(file), Options) ?? throw new JsonException("The file is empty.");

    public static T Read(Stream stream) =>
        JsonSerializer.Deserialize<T>(stream, Options) ?? throw new JsonException("The file is empty.");

    /// <summary>Writes the file without leaving a backup beside it.</summary>
    public void Export(T value) => File.WriteAllText(path, JsonSerializer.Serialize(value, Options));

    /// <summary>Damage is reported in the status. A file that cannot be opened throws, because its content may be fine.</summary>
    public LoadResult<T> Load()
    {
        var damaged = false;
        if (File.Exists(path))
        {
            if (TryRead(path) is { } value) return new(value, LoadStatus.Ok);
            damaged = true;
            SetAside();
        }
        if (File.Exists(BackupPath))
        {
            if (TryRead(BackupPath) is { } value)
            {
                File.Copy(BackupPath, path);
                return new(value, LoadStatus.RecoveredFromBackup);
            }
            damaged = true;
        }
        return new(new T(), damaged ? LoadStatus.Lost : LoadStatus.Missing);
    }

    public void Save(T value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var temp = path + ".tmp";
        using (var stream = File.Create(temp))
        {
            JsonSerializer.Serialize(stream, value, Options);
            stream.Flush(flushToDisk: true);
        }
        // A crash between the two moves is covered by loading the backup.
        if (File.Exists(path)) Patiently(() => File.Move(path, BackupPath, overwrite: true));
        Patiently(() => File.Move(temp, path));
    }

    /// <summary>Null when the content is damaged.</summary>
    static T? TryRead(string file)
    {
        T? value = null;
        try { Patiently(() => value = Read(file)); }
        catch (JsonException) { }
        return value;
    }

    /// <summary>Virus scanners and sync tools hold a new file for a moment, so try for about half a second.</summary>
    static void Patiently(Action action)
    {
        for (var attempt = 1; ; attempt++)
        {
            try { action(); return; }
            catch (IOException) when (attempt < 6) { Thread.Sleep(100); }
        }
    }

    void SetAside()
    {
        var name = $"{path}.damaged-{DateTime.Now:yyyyMMdd-HHmmss}";
        var target = name;
        for (var n = 2; File.Exists(target); n++) target = $"{name}-{n}";
        File.Move(path, target);
    }
}
