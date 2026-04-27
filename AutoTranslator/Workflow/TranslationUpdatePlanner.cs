namespace AutoTranslator.Workflow;

public sealed class TranslationUpdatePlanner
{
    private readonly Func<string, Dictionary<string, string>?> _loadJsonDictionary;

    public TranslationUpdatePlanner(Func<string, Dictionary<string, string>?> loadJsonDictionary)
    {
        _loadJsonDictionary = loadJsonDictionary;
    }

    public TranslationUpdateMode GetUpdateMode(
        string? outFile,
        string outDir,
        bool useFolderOutput,
        DateTime sourceModifiedTime,
        Dictionary<string, string> sourceDict)
    {
        if (useFolderOutput)
        {
            return GetFolderUpdateMode(outDir, sourceModifiedTime, sourceDict);
        }

        return GetSingleFileUpdateMode(outFile, sourceModifiedTime, sourceDict);
    }

    private TranslationUpdateMode GetFolderUpdateMode(
        string outDir,
        DateTime sourceModifiedTime,
        Dictionary<string, string> sourceDict)
    {
        if (!Directory.Exists(outDir))
        {
            return TranslationUpdateMode.Full;
        }

        string[] translatedFiles = Directory.GetFiles(outDir, "*.json", SearchOption.TopDirectoryOnly);
        if (!translatedFiles.Any())
        {
            return TranslationUpdateMode.Full;
        }

        DateTime oldestTranslated = translatedFiles.Min(File.GetLastWriteTime);
        if (sourceModifiedTime > oldestTranslated)
        {
            return TranslationUpdateMode.Partial;
        }

        HashSet<string> existingKeys = new(StringComparer.Ordinal);
        foreach (string file in translatedFiles)
        {
            Dictionary<string, string>? dict = _loadJsonDictionary(file);
            if (dict == null)
            {
                continue;
            }

            foreach (string key in dict.Keys)
            {
                existingKeys.Add(key);
            }
        }

        return sourceDict.Keys.All(existingKeys.Contains)
            ? TranslationUpdateMode.Skip
            : TranslationUpdateMode.Partial;
    }

    private TranslationUpdateMode GetSingleFileUpdateMode(
        string? outFile,
        DateTime sourceModifiedTime,
        Dictionary<string, string> sourceDict)
    {
        if (string.IsNullOrWhiteSpace(outFile) || !File.Exists(outFile))
        {
            return TranslationUpdateMode.Full;
        }

        DateTime translatedModifiedTime = File.GetLastWriteTime(outFile);
        if (sourceModifiedTime > translatedModifiedTime)
        {
            return TranslationUpdateMode.Partial;
        }

        Dictionary<string, string> existing =
            _loadJsonDictionary(outFile) ?? new Dictionary<string, string>(StringComparer.Ordinal);

        return sourceDict.Keys.All(existing.ContainsKey)
            ? TranslationUpdateMode.Skip
            : TranslationUpdateMode.Partial;
    }
}
