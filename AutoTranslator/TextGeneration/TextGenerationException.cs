using System.Net;

namespace AutoTranslator.TextGeneration;

public sealed class TextGenerationException : Exception
{
    public TextGenerationException(
        string message,
        string providerId,
        string displayName,
        string model,
        string requestUrl,
        HttpStatusCode? statusCode = null,
        string responseSnippet = "",
        Exception? innerException = null)
        : base(message, innerException)
    {
        ProviderId = providerId;
        DisplayName = displayName;
        Model = model;
        RequestUrl = requestUrl;
        StatusCode = statusCode;
        ResponseSnippet = responseSnippet;
    }

    public string ProviderId { get; }

    public string DisplayName { get; }

    public string Model { get; }

    public string RequestUrl { get; }

    public HttpStatusCode? StatusCode { get; }

    public string ResponseSnippet { get; }
}
