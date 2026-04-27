using AutoTranslator.Runtime;
using AutoTranslator.TextGeneration;
using AutoTranslator.Workflow;
using StardewModdingAPI;
using StardewModdingAPI.Events;

namespace AutoTranslator;
 
public class AutoTranslatorMod : Mod
{
    private ITextGenerationClient? TextClient;

    private AutoTranslatorRuntime? Runtime;

    private TranslatorSettings Settings = new();

    public override void Entry(IModHelper helper)
    {
        Settings = helper.ReadConfig<TranslatorSettings>();
        if (!InitializeRuntime(helper))
        {
            ((Mod)this).Monitor.Log("No valid text generation provider configured; auto-translation disabled.", LogLevel.Warn);
        }
        else
        {
            helper.Events.GameLoop.SaveLoaded += OnSaveLoaded;
        }
    }

    private bool InitializeRuntime(IModHelper helper)
    {
        Runtime = AutoTranslatorRuntime.Create(helper.DirectoryPath);
        TextGenerationInitializationResult result = Runtime.InitializeTextGeneration(Settings);

        if (!result.IsSuccess)
        {
            ((Mod)this).Monitor.Log(result.ErrorMessage, LogLevel.Warn);
            return false;
        }

        foreach (string line in result.Clients?.Diagnostics ?? Array.Empty<string>())
        {
            ((Mod)this).Monitor.Log(line, LogLevel.Info);
        }

        if (result.Clients == null)
        {
            return false;
        }

        TextClient = result.Clients;
        return true;
    }

    private async void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        string locale = GetTargetLanguage();
        ((Mod)this).Monitor.Log($"AutoTranslator: target locale = '{locale}', provider = '{TextClient!.DisplayName}'",
            (LogLevel)2);
        TranslationWorkflow workflow = Runtime!.CreateTranslationWorkflow(
            Settings,
            TextClient,
            (message, level) => ((Mod)this).Monitor.Log(message, level));
        await workflow.TranslateModI18nFilesAsync(locale);
        ((Mod)this).Monitor.Log("AutoTranslator i18n translation complete. Restart the game to apply new translations.",
            (LogLevel)2);
    }

    private string GetTargetLanguage()
    {
        if (!string.IsNullOrWhiteSpace(Settings.ForceTargetLanguage))
        {
            string forcedLocale = Settings.ForceTargetLanguage.Trim();
            ((Mod)this).Monitor.Log("Using forced target language: '" + forcedLocale + "'", (LogLevel)2);
            return forcedLocale;
        }

        string rawLocale = ((Mod)this).Helper.Translation.Locale;
        string detectedLocale = (Settings.UseGeneralLocale ? rawLocale.Split(new char[2] { '-', '_' }, 2)[0] : rawLocale);
        ((Mod)this).Monitor.Log($"Auto-detected target language: '{detectedLocale}' (from game locale: '{rawLocale}')",
            (LogLevel)2);
        return detectedLocale;
    }

}

