namespace AutoTranslator.TextGeneration;

public sealed class TextGenerationClientSet : ITextGenerationClient
{
    public TextGenerationClientSet(
        ITextGenerationClient primary,
        IReadOnlyList<ITextGenerationClient> fallbacks,
        IReadOnlyList<string> diagnostics)
    {
        Primary = primary;
        Fallbacks = fallbacks;
        Diagnostics = diagnostics;
    }

    public ITextGenerationClient Primary { get; }

    public IReadOnlyList<ITextGenerationClient> Fallbacks { get; }

    public IReadOnlyList<string> Diagnostics { get; }

    public string ProviderId => Primary.ProviderId;

    public string DisplayName => Primary.DisplayName;

    public string Model => Primary.Model;

    public async Task<string> GenerateTextAsync(string prompt, CancellationToken cancellationToken)
    {
        List<Exception> failures = [];
        foreach (ITextGenerationClient client in GetOrderedClients())
        {
            try
            {
                return await client.GenerateTextAsync(prompt, cancellationToken);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                failures.Add(ex);
            }
        }

        string details = string.Join(
            Environment.NewLine,
            failures.Select((failure, index) => $"#{index + 1}: {failure.Message}"));
        throw new InvalidOperationException(
            $"All configured text generation providers failed for primary provider '{Primary.ProviderId}'." +
            Environment.NewLine + details,
            failures.LastOrDefault());
    }

    private IEnumerable<ITextGenerationClient> GetOrderedClients()
    {
        yield return Primary;
        foreach (ITextGenerationClient fallback in Fallbacks)
        {
            yield return fallback;
        }
    }
}
