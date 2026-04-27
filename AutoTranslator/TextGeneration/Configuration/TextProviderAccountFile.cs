namespace AutoTranslator.TextGeneration.Configuration;

public sealed class TextProviderAccountFile
{
    public Dictionary<string, TextProviderAccount> Providers { get; set; } =
        new(StringComparer.OrdinalIgnoreCase);
}
