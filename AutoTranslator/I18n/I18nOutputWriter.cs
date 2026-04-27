using AutoTranslator.Serialization;
using AutoTranslator.Workflow;
using System.Text.Json;
using StardewModdingAPI;

namespace AutoTranslator.I18n;

public sealed class I18nOutputWriter
{
    private readonly I18nDocumentStore documentStore;
    private readonly TranslatorSettings settings;
    private readonly Action<string, LogLevel> log;

    public I18nOutputWriter(
        I18nDocumentStore documentStore,
        TranslatorSettings settings,
        Action<string, LogLevel> log)
    {
        this.documentStore = documentStore;
        this.settings = settings;
        this.log = log;
    }

    public void Write(
        bool useFolderOutput,
        string defaultDir,
        string outDir,
        string? outFile,
        Dictionary<string, string> translated,
        string modName,
        string rel,
        string locale,
        string capitalizedLocale,
        TranslationUpdateMode updateMode)
    {
        if (useFolderOutput)
        {
            WriteToFolderOutput(defaultDir, outDir, translated, modName, rel, capitalizedLocale);
            return;
        }

        if (outFile == null)
        {
            return;
        }

        File.WriteAllText(outFile, JsonSerializer.Serialize(translated, JsonDefaults.WriteIndentedOptions));
        log($"[AutoTranslator] Translated '{modName}/{rel}' -> {locale}.json ({updateMode})", LogLevel.Info);
    }

    private void WriteToFolderOutput(
        string defaultDir,
        string outDir,
        Dictionary<string, string> translated,
        string modName,
        string rel,
        string locale)
    {
        foreach (FolderOutputWriteResult result in documentStore.WriteToFolderOutput(defaultDir, outDir, translated))
        {
            if (result.IsSuccess)
            {
                if (settings.VerboseLogging)
                {
                    log($"[AutoTranslator] Wrote '{modName}/{rel}/{locale}/{Path.GetFileName(result.SourceFile)}'",
                        LogLevel.Info);
                }

                continue;
            }

            log(
                $"[AutoTranslator] Failed writing '{modName}/{rel}/{locale}/{Path.GetFileName(result.SourceFile)}': {result.Error?.Message}",
                LogLevel.Warn);
        }
    }
}
