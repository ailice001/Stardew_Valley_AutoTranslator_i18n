using AutoTranslator.Serialization;
using AutoTranslator.TextGeneration.Configuration;
using System.Text.Json;

namespace AutoTranslator.TextGeneration;

public sealed class TextGenerationResponseParser
{
    public string Parse(ResolvedTextProvider provider, string responseJson)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(responseJson, JsonDefaults.DocumentOptions);
            JsonElement? value = SelectToken(document.RootElement, provider.ResponsePath);

            string? text = value?.GetString();
            if (!string.IsNullOrWhiteSpace(text))
            {
                return RemoveReasoningBlock(text).Trim();
            }
        }
        catch (Exception ex) when (ex is JsonException or FormatException)
        {
            throw new TextGenerationException(
                $"Failed to parse JSON response from {provider.DisplayName}.",
                provider.ProviderId,
                provider.DisplayName,
                provider.Model,
                provider.RequestUrl,
                responseSnippet: Snippet(responseJson),
                innerException: ex);
        }

        throw new TextGenerationException(
            $"Failed to extract generated text from {provider.DisplayName} response path '{provider.ResponsePath}'.",
            provider.ProviderId,
            provider.DisplayName,
            provider.Model,
            provider.RequestUrl,
            responseSnippet: Snippet(responseJson));
    }

    private static JsonElement? SelectToken(JsonElement root, string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return root;
        }

        string normalized = path.StartsWith("$.")
            ? path[2..]
            : path.TrimStart('$', '.');

        JsonElement current = root;
        foreach (string segment in normalized.Split('.', StringSplitOptions.RemoveEmptyEntries))
        {
            if (!SelectSegment(current, segment, out current))
            {
                return null;
            }
        }

        return current;
    }

    private static bool SelectSegment(JsonElement current, string segment, out JsonElement next)
    {
        next = default;
        string propertyName = segment;
        int? index = null;
        int bracketStart = segment.IndexOf('[', StringComparison.Ordinal);
        if (bracketStart >= 0 && segment.EndsWith("]", StringComparison.Ordinal))
        {
            propertyName = segment[..bracketStart];
            string indexText = segment[(bracketStart + 1)..^1];
            if (int.TryParse(indexText, out int parsedIndex))
            {
                index = parsedIndex;
            }
        }

        if (!string.IsNullOrEmpty(propertyName))
        {
            if (current.ValueKind != JsonValueKind.Object || !current.TryGetProperty(propertyName, out JsonElement child))
            {
                return false;
            }

            current = child;
        }

        if (index.HasValue)
        {
            if (current.ValueKind != JsonValueKind.Array || index.Value < 0)
            {
                return false;
            }

            int i = 0;
            foreach (JsonElement item in current.EnumerateArray())
            {
                if (i == index.Value)
                {
                    next = item;
                    return true;
                }

                i++;
            }

            return false;
        }

        next = current;
        return true;
    }

    internal static string Snippet(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return "";
        }

        const int maxLength = 500;
        return value.Length <= maxLength ? value : value[..maxLength];
    }

    private static string RemoveReasoningBlock(string value)
    {
        string trimmed = value.TrimStart();
        const string startTag = "<think>";
        const string endTag = "</think>";

        if (!trimmed.StartsWith(startTag, StringComparison.OrdinalIgnoreCase))
        {
            return value;
        }

        int endIndex = trimmed.IndexOf(endTag, StringComparison.OrdinalIgnoreCase);
        return endIndex < 0
            ? value
            : trimmed[(endIndex + endTag.Length)..];
    }
}
