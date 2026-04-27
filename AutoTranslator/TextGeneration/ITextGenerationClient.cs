namespace AutoTranslator.TextGeneration;

public interface ITextGenerationClient
{
    string ProviderId { get; }

    string DisplayName { get; }

    string Model { get; }

    Task<string> GenerateTextAsync(string prompt, CancellationToken cancellationToken);
}
