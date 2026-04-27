using AutoTranslator.I18n;

namespace AutoTranslator.Workflow;

public sealed class TranslationDirectoryContext
{
    public TranslationDirectoryContext(string locale, ModI18nEntry entry)
    {
        Locale = locale;
        Entry = entry;
        RelativePath = Path.GetRelativePath(entry.ModDirectory, entry.I18nDirectory).Replace('\\', '/');
        DefaultDirectory = Path.Combine(entry.I18nDirectory, "default");
        UseFolderOutput = Directory.Exists(DefaultDirectory);
        CapitalizedLocale = GetCapitalizedLocale(locale);
        OutputDirectory = UseFolderOutput
            ? Path.Combine(entry.I18nDirectory, CapitalizedLocale)
            : entry.I18nDirectory;
        OutputFile = UseFolderOutput ? null : Path.Combine(entry.I18nDirectory, locale + ".json");
    }

    public string Locale { get; }

    public ModI18nEntry Entry { get; }

    public string RelativePath { get; }

    public string DefaultDirectory { get; }

    public bool UseFolderOutput { get; }

    public string CapitalizedLocale { get; }

    public string OutputDirectory { get; }

    public string? OutputFile { get; }

    public void EnsureOutputDirectory()
    {
        if (UseFolderOutput && !Directory.Exists(OutputDirectory))
        {
            Directory.CreateDirectory(OutputDirectory);
        }
    }

    private static string GetCapitalizedLocale(string locale)
    {
        if (string.IsNullOrWhiteSpace(locale))
        {
            return locale;
        }

        return char.ToUpper(locale[0]) + locale[1..].ToLower();
    }
}
