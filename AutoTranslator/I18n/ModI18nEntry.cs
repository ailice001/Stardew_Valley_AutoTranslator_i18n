namespace AutoTranslator.I18n;

public sealed class ModI18nEntry
{
    public ModI18nEntry(string modDirectory, string modName, string i18nDirectory)
    {
        ModDirectory = modDirectory;
        ModName = modName;
        I18nDirectory = i18nDirectory;
    }

    public string ModDirectory { get; }

    public string ModName { get; }

    public string I18nDirectory { get; }
}
