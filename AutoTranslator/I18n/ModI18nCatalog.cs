namespace AutoTranslator.I18n;

public sealed class ModI18nCatalog
{
    public IReadOnlyList<ModI18nEntry> FindEntries(string modsRoot)
    {
        if (!Directory.Exists(modsRoot))
        {
            return Array.Empty<ModI18nEntry>();
        }

        List<ModI18nEntry> entries = new();
        foreach (string modDir in Directory.GetDirectories(modsRoot))
        {
            string modName = Path.GetFileName(modDir);
            foreach (string i18nDir in Directory.GetDirectories(modDir, "i18n", SearchOption.AllDirectories))
            {
                entries.Add(new ModI18nEntry(modDir, modName, i18nDir));
            }
        }

        return entries;
    }

    public IReadOnlyList<string> FindModsWithoutI18n(string modsRoot)
    {
        if (!Directory.Exists(modsRoot))
        {
            return Array.Empty<string>();
        }

        List<string> modNames = new();
        foreach (string modDir in Directory.GetDirectories(modsRoot))
        {
            if (!Directory.GetDirectories(modDir, "i18n", SearchOption.AllDirectories).Any())
            {
                modNames.Add(Path.GetFileName(modDir));
            }
        }

        return modNames;
    }
}
