using System.Text.Json;
using System.Text.Json.Serialization;

namespace AutoReplyTyper.Core;

/// <summary>
/// Reads one reply and ignores the values it cannot use, so that a single bad value (an unknown
/// language, for example) costs that value and not the whole file.
/// </summary>
sealed class ReplyJsonConverter : JsonConverter<Reply>
{
    public override Reply? Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        if (document.RootElement.ValueKind != JsonValueKind.Object) return null;

        var reply = new Reply();
        foreach (var property in document.RootElement.EnumerateObject())
        {
            var value = property.Value;
            var text = value.ValueKind == JsonValueKind.String ? value.GetString()! : "";
            reply = property.Name.ToLowerInvariant() switch
            {
                "id" when Guid.TryParse(text, out var id) => reply with { Id = id },
                "title" => reply with { Title = text },
                "body" => reply with { Body = text },
                "language" when text.Equals("En", StringComparison.OrdinalIgnoreCase) => reply with { Language = ReplyLanguage.En },
                "isfavorite" => reply with { IsFavorite = value.ValueKind == JsonValueKind.True },
                _ => reply,
            };
        }
        return reply;
    }

    public override void Write(Utf8JsonWriter writer, Reply reply, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WriteString("id", reply.Id);
        writer.WriteString("title", reply.Title);
        writer.WriteString("body", reply.Body);
        writer.WriteString("language", reply.Language.ToString());
        writer.WriteBoolean("isFavorite", reply.IsFavorite);
        writer.WriteEndObject();
    }
}
