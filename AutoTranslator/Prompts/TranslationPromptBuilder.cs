using AutoTranslator.Serialization;
using System.Text.Json;

namespace AutoTranslator.Prompts;

public sealed class TranslationPromptBuilder
{
    public string BuildBatchPrompt(Dictionary<string, string> batchData, string targetLanguage)
    {
        return
            $"You are translating a JSON key-value dictionary used for Stardew Valley mod i18n.\n" +
            $"- Detect the source language automatically; translate to '{targetLanguage}'.\n" +
            "- Preserve placeholders and tokens EXACTLY as-is, including: $query, {{...}}, {{}}, %s, %d, {0}, {1}, and anything like $word or :token:. Do NOT translate or alter them.\n" +
            "- Return ONLY valid JSON with the same keys.\n" +
            "- Keep punctuation, formatting, and capitalization appropriate for the target language.\n" +
            $"JSON:\n{JsonSerializer.Serialize(batchData, JsonDefaults.WriteCompactOptions)}";
    }

    public string BuildSingleRetryPrompt(string text, string targetLanguage)
    {
        return
            $"Translate to '{targetLanguage}' preserving tokens like $query, {{...}}, and placeholders (e.g., {{0}}). Return ONLY text, no quotes.\n" +
            $"TEXT:\n{text}";
    }
}
