using AutoTranslator.Serialization;
using System.Text.Json;

namespace AutoTranslator.I18n;

public sealed class I18nDocumentStore
{
    public Dictionary<string, string>? LoadJsonDictionary(string filePath)
    {
        try
        {
            return LoadJsonDictionaryOrThrow(filePath);
        }
        catch
        {
            return null;
        }
    }

    public void LoadExistingTranslation(
        string? outFile,
        string outDir,
        bool useFolderOutput,
        Dictionary<string, string> translated)
    {
        if (useFolderOutput && Directory.Exists(outDir))
        {
            foreach (string file in Directory.GetFiles(outDir, "*.json", SearchOption.TopDirectoryOnly))
            {
                MergeLoadedDictionary(file, translated);
            }

            return;
        }

        if (string.IsNullOrWhiteSpace(outFile) || !File.Exists(outFile))
        {
            return;
        }

        MergeLoadedDictionary(outFile, translated);
    }

    public IReadOnlyList<FolderOutputWriteResult> WriteToFolderOutput(
        string defaultDir,
        string outDir,
        Dictionary<string, string> translated)
    {
        List<FolderOutputWriteResult> results = [];
        foreach (string sourceFile in Directory.GetFiles(defaultDir, "*.json", SearchOption.TopDirectoryOnly))
        {
            string outputFile = Path.Combine(outDir, Path.GetFileName(sourceFile));
            try
            {
                Dictionary<string, string> sourceMap =
                    LoadJsonDictionary(sourceFile) ?? new Dictionary<string, string>(StringComparer.Ordinal);
                Dictionary<string, string> outputMap = new(StringComparer.Ordinal);

                foreach (KeyValuePair<string, string> item in sourceMap)
                {
                    outputMap[item.Key] = translated.TryGetValue(item.Key, out string? value)
                        ? value
                        : item.Value;
                }

                File.WriteAllText(outputFile, JsonSerializer.Serialize(outputMap, JsonDefaults.WriteIndentedOptions));
                results.Add(new FolderOutputWriteResult(sourceFile, outputFile));
            }
            catch (Exception ex)
            {
                results.Add(new FolderOutputWriteResult(sourceFile, outputFile, ex));
            }
        }

        return results;
    }

    public I18nSourceDictionaryResult LoadSourceDictionary(string i18nDir)
    {
        List<string> sourceFiles = [];
        List<I18nSourceLoadError> errors = [];
        DateTime mostRecentModified = DateTime.MinValue;
        string defaultDir = Path.Combine(i18nDir, "default");

        if (Directory.Exists(defaultDir))
        {
            string[] files = Directory.GetFiles(defaultDir, "*.json", SearchOption.TopDirectoryOnly);
            sourceFiles.AddRange(files);
            if (files.Any())
            {
                mostRecentModified = files.Max(File.GetLastWriteTime);
            }

            Dictionary<string, string> merged = new(StringComparer.Ordinal);
            foreach (string file in files)
            {
                try
                {
                    Dictionary<string, string> dict = LoadJsonDictionaryOrThrow(file);
                    foreach (KeyValuePair<string, string> item in dict)
                    {
                        merged[item.Key] = item.Value;
                    }
                }
                catch (Exception ex)
                {
                    errors.Add(new I18nSourceLoadError(file, ex));
                }
            }

            if (merged.Any())
            {
                return new I18nSourceDictionaryResult(merged, sourceFiles, mostRecentModified, errors);
            }
        }

        string[] candidates = Directory.GetFiles(i18nDir, "*.json");
        if (!candidates.Any())
        {
            return new I18nSourceDictionaryResult(null, sourceFiles, mostRecentModified, errors);
        }

        string sourceFile =
            candidates.FirstOrDefault(path =>
                Path.GetFileName(path).Equals("en.json", StringComparison.OrdinalIgnoreCase)) ??
            candidates.FirstOrDefault(path =>
                Path.GetFileName(path).Equals("default.json", StringComparison.OrdinalIgnoreCase)) ??
            candidates.OrderBy(path => Path.GetFileName(path).Length).First();

        sourceFiles.Add(sourceFile);
        mostRecentModified = File.GetLastWriteTime(sourceFile);

        try
        {
            return new I18nSourceDictionaryResult(
                LoadJsonDictionaryOrThrow(sourceFile),
                sourceFiles,
                mostRecentModified,
                errors);
        }
        catch (Exception ex)
        {
            errors.Add(new I18nSourceLoadError(sourceFile, ex));
            return new I18nSourceDictionaryResult(null, sourceFiles, mostRecentModified, errors);
        }
    }

    private void MergeLoadedDictionary(string filePath, Dictionary<string, string> target)
    {
        Dictionary<string, string>? dict = LoadJsonDictionary(filePath);
        if (dict == null)
        {
            return;
        }

        foreach (KeyValuePair<string, string> item in dict)
        {
            target[item.Key] = item.Value;
        }
    }

    public Dictionary<string, string> LoadJsonDictionaryOrThrow(string filePath)
    {
        using JsonDocument document = JsonDefaults.ParseDocument(File.ReadAllText(filePath));
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("The i18n JSON root must be an object.");
        }

        Dictionary<string, string> dict = new(StringComparer.Ordinal);
        foreach (JsonProperty property in document.RootElement.EnumerateObject())
        {
            dict[property.Name] = ConvertI18nValueToString(filePath, property);
        }

        return dict;
    }

    private static string ConvertI18nValueToString(string filePath, JsonProperty property)
    {
        JsonElement value = property.Value;
        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString() ?? "",
            JsonValueKind.Number => value.GetRawText(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            JsonValueKind.Null => "",
            _ => throw new JsonException(
                $"Unsupported i18n value for key '{property.Name}' in '{filePath}'. Values must be strings or scalar values.")
        };
    }
}
