using AutoTranslator.TextGeneration.Configuration;

namespace AutoTranslator.TextGeneration;

public sealed class TextGenerationClientFactory
{
    private readonly HttpClient _httpClient;
    private readonly TextProviderAccountStore _accountStore;
    private readonly TextProviderPresetCatalog _presetCatalog;
    private readonly TextGenerationRequestBuilder _requestBuilder;
    private readonly TextGenerationResponseParser _responseParser;
    private readonly ProviderDiagnosticsReporter _diagnosticsReporter;

    public TextGenerationClientFactory(
        HttpClient httpClient,
        TextProviderAccountStore accountStore,
        TextProviderPresetCatalog presetCatalog,
        TextGenerationRequestBuilder requestBuilder,
        TextGenerationResponseParser responseParser,
        ProviderDiagnosticsReporter diagnosticsReporter)
    {
        _httpClient = httpClient;
        _accountStore = accountStore;
        _presetCatalog = presetCatalog;
        _requestBuilder = requestBuilder;
        _responseParser = responseParser;
        _diagnosticsReporter = diagnosticsReporter;
    }

    public TextGenerationClientSet Create(TranslatorSettings settings)
    {
        ITextGenerationClient primary = CreateRequiredClient(settings.Provider, out ResolvedTextProvider primaryProvider);
        List<ITextGenerationClient> fallbacks = [];
        List<string> diagnostics = [];

        if (settings.PrintProviderDiagnostics)
        {
            diagnostics.AddRange(_diagnosticsReporter.BuildReport(primaryProvider)
                .Select(line => $"[AutoTranslator] {line}"));
        }

        foreach (string providerId in ParseProviderList(settings.FallbackProviders))
        {
            ITextGenerationClient fallback = CreateRequiredClient(providerId, out ResolvedTextProvider fallbackProvider);
            fallbacks.Add(fallback);

            if (settings.PrintProviderDiagnostics)
            {
                diagnostics.AddRange(_diagnosticsReporter.BuildReport(fallbackProvider)
                    .Select(line => $"[AutoTranslator] Fallback {providerId}: {line}"));
            }
        }

        return new TextGenerationClientSet(primary, fallbacks, diagnostics);
    }

    private ITextGenerationClient CreateRequiredClient(string providerId, out ResolvedTextProvider resolvedProvider)
    {
        if (string.IsNullOrWhiteSpace(providerId))
        {
            throw new InvalidOperationException("Text provider id is empty.");
        }

        if (!_accountStore.TryGet(providerId, out TextProviderAccount? account))
        {
            throw new InvalidOperationException(
                $"Provider '{providerId}' is not configured in {_accountStore.ProvidersPath}. " +
                $"Create it from {_accountStore.ExamplePath}.");
        }

        resolvedProvider = ResolvedTextProvider.Create(providerId, account, _presetCatalog);
        return new HttpTextGenerationClient(_httpClient, resolvedProvider, _requestBuilder, _responseParser);
    }

    private static IEnumerable<string> ParseProviderList(string providers)
    {
        if (string.IsNullOrWhiteSpace(providers))
        {
            yield break;
        }

        foreach (string provider in providers.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!string.IsNullOrWhiteSpace(provider))
            {
                yield return provider;
            }
        }
    }
}
