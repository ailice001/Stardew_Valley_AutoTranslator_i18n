using AutoTranslator.TextGeneration;
using AutoTranslator.Prompts;
using StardewModdingAPI;

namespace AutoTranslator.I18n;

public sealed class TranslationReviewStore
{
    private readonly I18nDocumentStore documentStore;
    private readonly ITextGenerationClient textClient;
    private readonly TranslationPromptBuilder promptBuilder;
    private readonly TranslatorSettings settings;
    private readonly Action<string, LogLevel> log;

    public TranslationReviewStore(
        I18nDocumentStore documentStore,
        ITextGenerationClient textClient,
        TranslationPromptBuilder promptBuilder,
        TranslatorSettings settings,
        Action<string, LogLevel> log)
    {
        this.documentStore = documentStore;
        this.textClient = textClient;
        this.promptBuilder = promptBuilder;
        this.settings = settings;
        this.log = log;
    }

    public async Task ProcessReviewFilesAsync(
        string modDir,
        string modName,
        string rel,
        string locale,
        Dictionary<string, string> translated)
    {
        string reviewDir = Path.Combine(modDir, "forreview");
        if (!Directory.Exists(reviewDir))
        {
            return;
        }

        string[] reviewFiles = Directory.GetFiles(reviewDir, rel.Replace('/', '_') + "_" + locale + "_*.*");
        if (!reviewFiles.Any())
        {
            return;
        }

        if (settings.VerboseLogging)
        {
            log($"[AutoTranslator] Processing {reviewFiles.Length} review file(s) for '{modName}/{rel}'", LogLevel.Info);
        }

        foreach (string file in reviewFiles)
        {
            await ProcessSingleReviewFile(file, locale, translated);
        }
    }

    private async Task ProcessSingleReviewFile(string file, string locale, Dictionary<string, string> translated)
    {
        string fileName = Path.GetFileName(file);
        try
        {
            if (fileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                Dictionary<string, string> dict = documentStore.LoadJsonDictionaryOrThrow(file);
                foreach (KeyValuePair<string, string> item in dict)
                {
                    translated[item.Key] = item.Value;
                }
            }
            else
            {
                string key = fileName.Split('_').Last().Split('.')[0];
                string text = File.ReadAllText(file);
                string prompt = promptBuilder.BuildSingleRetryPrompt(text, locale);
                translated[key] = await textClient.GenerateTextAsync(prompt, CancellationToken.None);
            }

            File.Delete(file);
            if (settings.VerboseLogging)
            {
                log("[AutoTranslator] Processed review file '" + fileName + "'", LogLevel.Info);
            }

            await Task.Delay(settings.CallDelayMs);
        }
        catch (Exception ex)
        {
            log("[AutoTranslator] Failed to process review file '" + fileName + "': " + ex.Message, LogLevel.Error);
        }
    }
}
