namespace AutoTranslator.I18n;

public sealed class I18nSourceDictionaryResult
{
    public I18nSourceDictionaryResult(
        Dictionary<string, string>? source,
        IReadOnlyList<string> sourceFiles,
        DateTime mostRecentModified,
        IReadOnlyList<I18nSourceLoadError> errors)
    {
        Source = source;
        SourceFiles = sourceFiles;
        MostRecentModified = mostRecentModified;
        Errors = errors;
    }

    public Dictionary<string, string>? Source { get; }

    public IReadOnlyList<string> SourceFiles { get; }

    public DateTime MostRecentModified { get; }

    public IReadOnlyList<I18nSourceLoadError> Errors { get; }
}
