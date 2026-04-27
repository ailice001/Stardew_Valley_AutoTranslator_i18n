using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text;

namespace AutoTranslator.Serialization;

public static class JsonDefaults
{
    public static JsonSerializerOptions ReadOptions { get; } = CreateReadOptions();

    public static JsonSerializerOptions WriteIndentedOptions { get; } = CreateWriteIndentedOptions();

    public static JsonSerializerOptions WriteCompactOptions { get; } = CreateWriteCompactOptions();

    public static JsonDocumentOptions DocumentOptions { get; } = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip
    };

    public static string NormalizeJsonText(string json)
    {
        if (string.IsNullOrEmpty(json))
        {
            return json;
        }

        return StripComments(json);
    }

    public static T? Deserialize<T>(string json)
    {
        return JsonSerializer.Deserialize<T>(NormalizeJsonText(json), ReadOptions);
    }

    public static JsonDocument ParseDocument(string json)
    {
        return JsonDocument.Parse(NormalizeJsonText(json), DocumentOptions);
    }

    public static JsonNode? CloneNode(JsonNode? node)
    {
        return node == null
            ? null
            : JsonNode.Parse(node.ToJsonString(WriteCompactOptions), documentOptions: DocumentOptions);
    }

    public static JsonObject CloneObject(JsonObject source)
    {
        return CloneNode(source)?.AsObject() ?? new JsonObject();
    }

    private static JsonSerializerOptions CreateReadOptions()
    {
        return new JsonSerializerOptions
        {
            AllowTrailingCommas = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            PropertyNameCaseInsensitive = true
        };
    }

    private static JsonSerializerOptions CreateWriteIndentedOptions()
    {
        return new JsonSerializerOptions(ReadOptions)
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };
    }

    private static JsonSerializerOptions CreateWriteCompactOptions()
    {
        return new JsonSerializerOptions(ReadOptions)
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };
    }

    private static string StripComments(string value)
    {
        StringBuilder builder = new(value.Length);
        bool inString = false;
        bool escaped = false;

        for (int i = 0; i < value.Length; i++)
        {
            char current = value[i];
            char next = i + 1 < value.Length ? value[i + 1] : '\0';

            if (escaped)
            {
                builder.Append(current);
                escaped = false;
                continue;
            }

            if (inString)
            {
                builder.Append(current);
                if (current == '\\')
                {
                    escaped = true;
                }
                else if (current == '"')
                {
                    inString = false;
                }

                continue;
            }

            if (current == '"')
            {
                builder.Append(current);
                inString = true;
                continue;
            }

            if (current == '/' && next == '/')
            {
                i = SkipLineComment(value, i + 2, builder);
                continue;
            }

            if (current == '/' && next == '*')
            {
                i = SkipBlockComment(value, i + 2, builder);
                continue;
            }

            if (current == '#')
            {
                i = SkipLineComment(value, i + 1, builder);
                continue;
            }

            builder.Append(current);
        }

        return builder.ToString();
    }

    private static int SkipLineComment(string value, int start, StringBuilder builder)
    {
        int i = start;
        for (; i < value.Length; i++)
        {
            char current = value[i];
            if (current == '\r')
            {
                builder.Append(current);
                if (i + 1 < value.Length && value[i + 1] == '\n')
                {
                    builder.Append('\n');
                    i++;
                }

                return i;
            }

            if (current == '\n')
            {
                builder.Append(current);
                return i;
            }
        }

        return value.Length;
    }

    private static int SkipBlockComment(string value, int start, StringBuilder builder)
    {
        int i = start;
        for (; i < value.Length; i++)
        {
            char current = value[i];
            if (current == '\r')
            {
                builder.Append(current);
                if (i + 1 < value.Length && value[i + 1] == '\n')
                {
                    builder.Append('\n');
                    i++;
                }

                continue;
            }

            if (current == '\n')
            {
                builder.Append(current);
                continue;
            }

            if (current == '*' && i + 1 < value.Length && value[i + 1] == '/')
            {
                return i + 1;
            }
        }

        return value.Length;
    }
}
