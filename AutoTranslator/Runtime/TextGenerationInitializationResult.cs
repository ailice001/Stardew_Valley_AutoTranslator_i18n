using AutoTranslator.TextGeneration;

namespace AutoTranslator.Runtime;

public sealed class TextGenerationInitializationResult
{
    private TextGenerationInitializationResult(
        bool isSuccess,
        TextGenerationClientSet? clients,
        string errorMessage)
    {
        IsSuccess = isSuccess;
        Clients = clients;
        ErrorMessage = errorMessage;
    }

    public bool IsSuccess { get; }

    public TextGenerationClientSet? Clients { get; }

    public string ErrorMessage { get; }

    public static TextGenerationInitializationResult Success(TextGenerationClientSet clients)
    {
        return new TextGenerationInitializationResult(true, clients, "");
    }

    public static TextGenerationInitializationResult Failure(string errorMessage)
    {
        return new TextGenerationInitializationResult(false, null, errorMessage);
    }
}
