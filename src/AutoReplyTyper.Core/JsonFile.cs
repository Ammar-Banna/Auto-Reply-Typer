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
        Converters = { new JsonStringEnumConverter() },
    };

    string BackupPath => path + ".bak";

    public static T Read(string file) =>
        JsonSerializer.Deserialize<T>(File.ReadAllText(file), Options) ?? throw new JsonException("The file is empty.");

    public static T Read(Stream stream) =>
        JsonSerializer.Deserialize<T>(stream, Options) ?? throw new JsonException("The file is empty.");

    /// <summary>Writes the file without leaving a backup beside it.</summary>
    public void Export(T value) => File.WriteAllText(path, JsonSerializer.Serialize(value, Options));

    public LoadResult<T> Load()
    {
        var existed = File.Exists(path);
        if (existed)
        {
            try { return new(Read(path), LoadStatus.Ok); }
            catch (JsonException) { SetAside(); }
        }
        if (File.Exists(BackupPath))
        {
            try
            {
                var value = Read(BackupPath);
                File.Copy(BackupPath, path);
                return new(value, LoadStatus.RecoveredFromBackup);
            }
            catch (JsonException) { existed = true; }
        }
        return new(new T(), existed ? LoadStatus.Lost : LoadStatus.Missing);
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
        if (File.Exists(path)) File.Move(path, BackupPath, overwrite: true);
        File.Move(temp, path); // a crash between the two moves is covered by loading the backup
    }

    void SetAside()
    {
        var target = $"{path}.damaged-{DateTime.Now:yyyyMMdd-HHmmss}";
        for (var n = 2; File.Exists(target); n++) target = $"{path}.damaged-{DateTime.Now:yyyyMMdd-HHmmss}-{n}";
        File.Move(path, target);
    }
}
