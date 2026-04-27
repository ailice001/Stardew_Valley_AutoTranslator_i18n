namespace AutoTranslator.I18n;

public sealed class I18nSourceLoadError
{
    public I18nSourceLoadError(string filePath, Exception error)
    {
        FilePath = filePath;
        Error = error;
    }

    public string FilePath { get; }

    public Exception Error { get; }
}
