using System.Net;
using AutoTranslator.TextGeneration.Configuration;

namespace AutoTranslator.TextGeneration;

public sealed class HttpTextGenerationClient : ITextGenerationClient
{
    private readonly HttpClient _httpClient;
    private readonly ResolvedTextProvider _provider;
    private readonly TextGenerationRequestBuilder _requestBuilder;
    private readonly TextGenerationResponseParser _responseParser;

    public HttpTextGenerationClient(
        HttpClient httpClient,
        ResolvedTextProvider provider,
        TextGenerationRequestBuilder requestBuilder,
        TextGenerationResponseParser responseParser)
    {
        _httpClient = httpClient;
        _provider = provider;
        _requestBuilder = requestBuilder;
        _responseParser = responseParser;
    }

    public string ProviderId => _provider.ProviderId;

    public string DisplayName => _provider.DisplayName;

    public string Model => _provider.Model;

    public async Task<string> GenerateTextAsync(string prompt, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = _requestBuilder.Build(_provider, prompt);
        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
        string responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw CreateHttpException(response.StatusCode, responseBody);
        }

        return _responseParser.Parse(_provider, responseBody);
    }

    private TextGenerationException CreateHttpException(HttpStatusCode statusCode, string responseBody)
    {
        string message = $"Text generation request failed for {_provider.DisplayName} with HTTP {(int)statusCode}.";
        if (statusCode == HttpStatusCode.NotFound)
        {
            message += " Check whether endpoint was appended twice or whether the model URL is wrong.";
        }

        return new TextGenerationException(
            message,
            _provider.ProviderId,
            _provider.DisplayName,
            _provider.Model,
            _provider.RequestUrl,
            statusCode,
            TextGenerationResponseParser.Snippet(responseBody));
    }
}
