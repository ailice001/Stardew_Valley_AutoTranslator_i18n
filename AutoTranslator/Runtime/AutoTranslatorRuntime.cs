using AutoTranslator.I18n;
using AutoTranslator.Prompts;
using AutoTranslator.TextGeneration;
using AutoTranslator.TextGeneration.Configuration;
using AutoTranslator.Workflow;
using StardewModdingAPI;

namespace AutoTranslator.Runtime;

public sealed class AutoTranslatorRuntime : IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly TextGenerationClientFactory _textGenerationClientFactory;

    private AutoTranslatorRuntime(
        string rootDirectory,
        HttpClient httpClient,
        TextGenerationClientFactory textGenerationClientFactory)
    {
        RootDirectory = rootDirectory;
        _httpClient = httpClient;
        _textGenerationClientFactory = textGenerationClientFactory;
    }

    public string RootDirectory { get; }

    public static AutoTranslatorRuntime Create(string rootDirectory)
    {
        HttpClient httpClient = new()
        {
            Timeout = TimeSpan.FromSeconds(90)
        };

        TextProviderAccountStore accountStore = new(rootDirectory);
        TextProviderPresetCatalog presetCatalog = TextProviderPresetCatalog.CreateDefault();
        TextGenerationRequestBuilder requestBuilder = new();
        TextGenerationResponseParser responseParser = new();
        ProviderDiagnosticsReporter diagnosticsReporter = new();
        TextGenerationClientFactory textGenerationClientFactory = new(
            httpClient,
            accountStore,
            presetCatalog,
            requestBuilder,
            responseParser,
            diagnosticsReporter);

        return new AutoTranslatorRuntime(rootDirectory, httpClient, textGenerationClientFactory);
    }

    public TextGenerationInitializationResult InitializeTextGeneration(TranslatorSettings settings)
    {
        try
        {
            TextGenerationClientSet clients = _textGenerationClientFactory.Create(settings);
            return TextGenerationInitializationResult.Success(clients);
        }
        catch (Exception ex)
        {
            return TextGenerationInitializationResult.Failure(
                $"Text generation provider initialization failed: {ex.Message}");
        }
    }

    public TranslationWorkflow CreateTranslationWorkflow(
        TranslatorSettings settings,
        ITextGenerationClient textClient,
        Action<string, LogLevel> log)
    {
        I18nDocumentStore documentStore = new();
        return new TranslationWorkflow(
            settings,
            textClient,
            new TranslationPromptBuilder(),
            documentStore,
            new I18nOutputWriter(documentStore, settings, log),
            new ModI18nCatalog(),
            new TranslationUpdatePlanner(documentStore.LoadJsonDictionary),
            Path.Combine(Constants.GamePath, "Mods"),
            log);
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }
}
