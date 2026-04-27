namespace AutoTranslator.I18n;

public sealed class FolderOutputWriteResult
{
    public FolderOutputWriteResult(string sourceFile, string outputFile, Exception? error = null)
    {
        SourceFile = sourceFile;
        OutputFile = outputFile;
        Error = error;
    }

    public string SourceFile { get; }

    public string OutputFile { get; }

    public Exception? Error { get; }

    public bool IsSuccess => Error == null;
}
