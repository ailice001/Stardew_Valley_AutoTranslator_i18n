namespace AutoTranslator;

public sealed class TranslatorSettings
{
    public string Provider { get; set; } = "deepseek";

    public string FallbackProviders { get; set; } = "";

    public bool UseGeneralLocale { get; set; } = true;

    public string ForceTargetLanguage { get; set; } = "";

    public bool EnableSmartUpdates { get; set; } = true;

    public bool ForceFullRetranslation { get; set; }

    public int BatchSize { get; set; } = 20;

    public int CallDelayMs { get; set; } = 800;

    public bool RetryOnFailure { get; set; } = true;

    public bool VerboseLogging { get; set; }

    public bool ShowSkipMessages { get; set; }

    public bool PrintProviderDiagnostics { get; set; } = true;
}
