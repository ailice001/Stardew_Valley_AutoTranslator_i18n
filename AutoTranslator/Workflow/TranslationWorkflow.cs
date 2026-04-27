using AutoTranslator.I18n;
using AutoTranslator.Prompts;
using AutoTranslator.TextGeneration;
using StardewModdingAPI;

namespace AutoTranslator.Workflow;

public sealed class TranslationWorkflow
{
    private readonly TranslatorSettings settings;
    private readonly ITextGenerationClient textClient;
    private readonly TranslationPromptBuilder promptBuilder;
    private readonly I18nDocumentStore documentStore;
    private readonly I18nOutputWriter outputWriter;
    private readonly ModI18nCatalog i18nCatalog;
    private readonly TranslationUpdatePlanner updatePlanner;
    private readonly string modsRoot;
    private readonly Action<string, LogLevel> log;

    public TranslationWorkflow(
        TranslatorSettings settings,
        ITextGenerationClient textClient,
        TranslationPromptBuilder promptBuilder,
        I18nDocumentStore documentStore,
        I18nOutputWriter outputWriter,
        ModI18nCatalog i18nCatalog,
        TranslationUpdatePlanner updatePlanner,
        string modsRoot,
        Action<string, LogLevel> log)
    {
        this.settings = settings;
        this.textClient = textClient;
        this.promptBuilder = promptBuilder;
        this.documentStore = documentStore;
        this.outputWriter = outputWriter;
        this.i18nCatalog = i18nCatalog;
        this.updatePlanner = updatePlanner;
        this.modsRoot = modsRoot;
        this.log = log;
    }

    public async Task TranslateModI18nFilesAsync(string locale)
    {
        if (settings.ShowSkipMessages)
        {
            foreach (string modName in i18nCatalog.FindModsWithoutI18n(modsRoot))
            {
                log("[AutoTranslator] Skipping '" + modName + "': no i18n/ folder", LogLevel.Info);
            }
        }

        List<ModI18nEntry> entries = i18nCatalog.FindEntries(modsRoot).ToList();
        for (int i = 0; i < entries.Count; i++)
        {
            ModI18nEntry entry = entries[i];
            string relativePath = Path.GetRelativePath(entry.ModDirectory, entry.I18nDirectory).Replace('\\', '/');
            log(
                $"[AutoTranslator] Task {i + 1}/{entries.Count}: translating '{entry.ModName}/{relativePath}'",
                LogLevel.Info);

            await TranslateI18nDirectory(new TranslationDirectoryContext(locale, entry));
        }
    }

    private async Task TranslateI18nDirectory(TranslationDirectoryContext context)
    {
        context.EnsureOutputDirectory();
        Dictionary<string, string> translated = new(StringComparer.Ordinal);

        TranslationReviewStore reviewStore = new(documentStore, textClient, promptBuilder, settings, log);
        await reviewStore.ProcessReviewFilesAsync(
            context.Entry.ModDirectory,
            context.Entry.ModName,
            context.RelativePath,
            context.Locale,
            translated);

        I18nSourceDictionaryResult sourceResult = documentStore.LoadSourceDictionary(context.Entry.I18nDirectory);
        foreach (I18nSourceLoadError error in sourceResult.Errors)
        {
            log(
                $"[AutoTranslator] Error reading '{context.Entry.ModName}/{context.RelativePath}/{Path.GetFileName(error.FilePath)}': {error.Error.Message}",
                LogLevel.Error);
        }

        Dictionary<string, string>? sourceDict = sourceResult.Source;
        if (sourceDict == null)
        {
            if (!sourceResult.SourceFiles.Any())
            {
                log($"[AutoTranslator] Skipping '{context.Entry.ModName}/{context.RelativePath}': no JSON source", LogLevel.Info);
            }
            else
            {
                log(
                    $"[AutoTranslator] Skipping '{context.Entry.ModName}/{context.RelativePath}': source JSON exists but no valid i18n dictionary could be loaded.",
                    LogLevel.Error);
            }

            return;
        }

        log(
            $"[AutoTranslator] Task '{context.Entry.ModName}/{context.RelativePath}': loaded {sourceResult.SourceFiles.Count} source file(s), {sourceDict.Count} key(s).",
            LogLevel.Info);

        TranslationUpdateMode updateMode = GetUpdateMode(context,
            sourceResult.MostRecentModified,
            sourceDict,
            translated);

        if (updateMode == TranslationUpdateMode.Skip && !translated.Any())
        {
            log(
                $"[AutoTranslator] Task '{context.Entry.ModName}/{context.RelativePath}': skipped, translation is up to date.",
                LogLevel.Info);
            return;
        }

        if (updateMode == TranslationUpdateMode.Partial)
        {
            LoadExistingTranslation(context, translated);
        }

        List<string> keysToTranslate = GetKeysToTranslate(sourceDict, translated, updateMode);
        if (!keysToTranslate.Any())
        {
            if (settings.ShowSkipMessages)
            {
                log($"[AutoTranslator] No new keys to translate for '{context.Entry.ModName}/{context.RelativePath}'", LogLevel.Info);
            }

            return;
        }

        if (settings.VerboseLogging)
        {
            log($"[AutoTranslator] '{context.Entry.ModName}/{context.RelativePath}': {updateMode} - translating {keysToTranslate.Count} keys",
                LogLevel.Info);
        }

        await TranslateSpecificKeys(
            keysToTranslate,
            sourceDict,
            translated,
            context.Entry.ModName,
            context.RelativePath,
            context.Locale);
        outputWriter.Write(
            context.UseFolderOutput,
            context.DefaultDirectory,
            context.OutputDirectory,
            context.OutputFile,
            translated,
            context.Entry.ModName,
            context.RelativePath,
            context.Locale,
            context.CapitalizedLocale,
            updateMode);
    }

    private TranslationUpdateMode GetUpdateMode(
        TranslationDirectoryContext context,
        DateTime sourceModifiedTime,
        Dictionary<string, string> sourceDict,
        Dictionary<string, string> translated)
    {
        if (settings.EnableSmartUpdates && !settings.ForceFullRetranslation)
        {
            TranslationUpdateMode updateMode = updatePlanner.GetUpdateMode(
                context.OutputFile,
                context.OutputDirectory,
                context.UseFolderOutput,
                sourceModifiedTime,
                sourceDict);
            if (updateMode == TranslationUpdateMode.Skip && !translated.Any() && settings.ShowSkipMessages)
            {
                log($"[AutoTranslator] Skipping '{context.Entry.ModName}/{context.RelativePath}': translation is up to date", LogLevel.Info);
            }

            return updateMode;
        }

        if (settings.ForceFullRetranslation && settings.VerboseLogging)
        {
            log($"[AutoTranslator] Force full retranslation enabled for '{context.Entry.ModName}/{context.RelativePath}'", LogLevel.Info);
        }

        return TranslationUpdateMode.Full;
    }

    private void LoadExistingTranslation(TranslationDirectoryContext context, Dictionary<string, string> translated)
    {
        try
        {
            documentStore.LoadExistingTranslation(
                context.OutputFile,
                context.OutputDirectory,
                context.UseFolderOutput,
                translated);
        }
        catch (Exception ex)
        {
            log("[AutoTranslator] Warning: Failed to load existing translation: " + ex.Message, LogLevel.Warn);
        }
    }

    private static List<string> GetKeysToTranslate(
        Dictionary<string, string> sourceDict,
        Dictionary<string, string> translated,
        TranslationUpdateMode updateMode)
    {
        if (updateMode == TranslationUpdateMode.Full)
        {
            return sourceDict.Keys.ToList();
        }

        return sourceDict.Keys
            .Where(key => !translated.ContainsKey(key) || string.IsNullOrWhiteSpace(translated[key]))
            .ToList();
    }

    private async Task TranslateSpecificKeys(
        List<string> keysToTranslate,
        Dictionary<string, string> sourceDict,
        Dictionary<string, string> translated,
        string modName,
        string rel,
        string locale)
    {
        Dictionary<string, string> subsetDict = keysToTranslate.ToDictionary(
            key => key,
            key => sourceDict[key],
            StringComparer.Ordinal);
        Dictionary<string, string> subsetTranslated = new(StringComparer.Ordinal);

        BatchTranslationService translationService = new(textClient, promptBuilder, settings, modsRoot, log);
        await translationService.TranslateAsync(subsetDict, subsetTranslated, modName, rel, locale);

        foreach (KeyValuePair<string, string> item in subsetTranslated)
        {
            translated[item.Key] = item.Value;
        }
    }
}
