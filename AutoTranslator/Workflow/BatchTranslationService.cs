using AutoTranslator.Prompts;
using AutoTranslator.Serialization;
using AutoTranslator.TextGeneration;
using StardewModdingAPI;
using System.Text.Json;
using System.Net;

namespace AutoTranslator.Workflow;

public sealed class BatchTranslationService
{
    private readonly ITextGenerationClient client;
    private readonly TranslationPromptBuilder promptBuilder;
    private readonly TranslatorSettings settings;
    private readonly string modsRoot;
    private readonly Action<string, LogLevel> log;

    public BatchTranslationService(
        ITextGenerationClient client,
        TranslationPromptBuilder promptBuilder,
        TranslatorSettings settings,
        string modsRoot,
        Action<string, LogLevel> log)
    {
        this.client = client;
        this.promptBuilder = promptBuilder;
        this.settings = settings;
        this.modsRoot = modsRoot;
        this.log = log;
    }

    public async Task TranslateAsync(
        Dictionary<string, string> sourceDict,
        Dictionary<string, string> translated,
        string modName,
        string rel,
        string locale)
    {
        List<string> keys = sourceDict.Keys.ToList();
        int totalKeys = keys.Count;
        int batchSize = Math.Max(1, settings.BatchSize);
        int totalBatches = (int)Math.Ceiling((double)totalKeys / batchSize);
        int nextPct = 10;

        for (int i = 0; i < totalKeys; i += batchSize)
        {
            List<string> batchKeys = keys.Skip(i).Take(batchSize).ToList();
            await TranslateBatch(batchKeys, sourceDict, translated, modName, rel, locale, i / batchSize + 1, totalBatches);

            int pct = (int)Math.Min(100f, (float)(i + batchSize) * 100f / totalKeys);
            if (pct >= nextPct && settings.VerboseLogging)
            {
                log($"[AutoTranslator] '{modName}/{rel}': {pct}% complete", LogLevel.Info);
                nextPct += 10;
            }

            await Task.Delay(settings.CallDelayMs);
        }
    }

    private async Task TranslateBatch(
        List<string> batchKeys,
        Dictionary<string, string> sourceDict,
        Dictionary<string, string> translated,
        string modName,
        string rel,
        string locale,
        int batchNum,
        int totalBatches)
    {
        List<string> validKeys = new();
        foreach (string key in batchKeys)
        {
            if (!sourceDict.ContainsKey(key))
            {
                log($"[AutoTranslator] Warning: Key '{key}' not found in source dictionary for '{modName}/{rel}' - skipping",
                    LogLevel.Warn);
                continue;
            }

            validKeys.Add(key);
        }

        if (!validKeys.Any())
        {
            return;
        }

        Dictionary<string, string> batchData = validKeys.ToDictionary(key => key, key => sourceDict[key]);
        string prompt = promptBuilder.BuildBatchPrompt(batchData, locale);

        try
        {
            log(
                $"[AutoTranslator] File '{modName}/{rel}': batch {batchNum}/{totalBatches}, sending {validKeys.Count} keys.",
                LogLevel.Info);
            string rawJson = await client.GenerateTextAsync(prompt, CancellationToken.None);
            Dictionary<string, string>? batchResult = ParseBatchJson(rawJson);
            if (batchResult != null)
            {
                batchResult = new Dictionary<string, string>(batchResult, StringComparer.Ordinal);
            }

            if (batchResult == null)
            {
                await HandleBatchFailure(validKeys, sourceDict, translated, modName, rel, locale, batchNum, rawJson);
                return;
            }

            foreach (KeyValuePair<string, string> item in batchResult)
            {
                translated[item.Key] = item.Value;
            }

            if (settings.VerboseLogging)
            {
                log(
                    $"[AutoTranslator] File '{modName}/{rel}': batch {batchNum}/{totalBatches} completed, received {batchResult.Count} keys.",
                    LogLevel.Info);
            }
        }
        catch (Exception ex)
        {
            if (IsNonRetryableProviderFailure(ex))
            {
                log($"[AutoTranslator] Non-retryable API error batch #{batchNum} for '{modName}/{rel}': {ex.Message}",
                    LogLevel.Error);
                throw;
            }

            log($"[AutoTranslator] API error batch #{batchNum} for '{modName}/{rel}': {ex.Message}", LogLevel.Error);
            await RetryIndividualTranslations(validKeys, sourceDict, translated, modName, rel, locale);
        }
    }

    private static bool IsNonRetryableProviderFailure(Exception exception)
    {
        for (Exception? current = exception; current != null; current = current.InnerException)
        {
            if (current is TextGenerationException textGenerationException &&
                textGenerationException.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                return true;
            }
        }

        return false;
    }

    private static Dictionary<string, string>? ParseBatchJson(string rawText)
    {
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(rawText, JsonDefaults.ReadOptions);
        }
        catch (JsonException)
        {
            string? jsonObject = ExtractJsonObject(rawText);
            return jsonObject == null
                ? null
                : JsonSerializer.Deserialize<Dictionary<string, string>>(jsonObject, JsonDefaults.ReadOptions);
        }
    }

    private static string? ExtractJsonObject(string value)
    {
        int start = value.IndexOf('{');
        if (start < 0)
        {
            return null;
        }

        bool inString = false;
        bool escaped = false;
        int depth = 0;
        for (int i = start; i < value.Length; i++)
        {
            char ch = value[i];
            if (escaped)
            {
                escaped = false;
                continue;
            }

            if (ch == '\\' && inString)
            {
                escaped = true;
                continue;
            }

            if (ch == '"')
            {
                inString = !inString;
                continue;
            }

            if (inString)
            {
                continue;
            }

            if (ch == '{')
            {
                depth++;
            }
            else if (ch == '}')
            {
                depth--;
                if (depth == 0)
                {
                    return value[start..(i + 1)];
                }
            }
        }

        return null;
    }

    private async Task HandleBatchFailure(
        List<string> keys,
        Dictionary<string, string> sourceDict,
        Dictionary<string, string> translated,
        string modName,
        string rel,
        string locale,
        int batchNum,
        string rawJson)
    {
        if (!settings.RetryOnFailure)
        {
            return;
        }

        string reviewDir = Path.Combine(modsRoot, modName, "forreview");
        Directory.CreateDirectory(reviewDir);
        string reviewFile = Path.Combine(reviewDir, $"{rel.Replace('/', '_')}_{locale}_batch{batchNum}.json");
        File.WriteAllText(reviewFile, rawJson);
        log($"[AutoTranslator] Bad JSON batch #{batchNum} saved to forreview", LogLevel.Error);
        await RetryIndividualTranslations(keys, sourceDict, translated, modName, rel, locale);
    }

    private async Task RetryIndividualTranslations(
        List<string> keys,
        Dictionary<string, string> sourceDict,
        Dictionary<string, string> translated,
        string modName,
        string rel,
        string locale)
    {
        foreach (string key in keys)
        {
            if (!sourceDict.ContainsKey(key))
            {
                log($"[AutoTranslator] Warning: Key '{key}' not found in source dictionary for '{modName}/{rel}' during retry - skipping",
                    LogLevel.Warn);
                continue;
            }

            try
            {
                log($"[AutoTranslator] Retrying key '{key}' for '{modName}/{rel}'.", LogLevel.Trace);
                string prompt = promptBuilder.BuildSingleRetryPrompt(sourceDict[key], locale);
                translated[key] = await client.GenerateTextAsync(prompt, CancellationToken.None);
            }
            catch (Exception ex)
            {
                if (!settings.RetryOnFailure)
                {
                    continue;
                }

                string reviewDir = Path.Combine(modsRoot, modName, "forreview");
                Directory.CreateDirectory(reviewDir);
                string reviewFile = Path.Combine(reviewDir, $"{rel.Replace('/', '_')}_{locale}_{key}.txt");
                File.WriteAllText(reviewFile, sourceDict[key]);
                log($"[AutoTranslator] Failed retry '{key}' ({ex.Message}), saved to forreview", LogLevel.Error);
            }
        }
    }
}
