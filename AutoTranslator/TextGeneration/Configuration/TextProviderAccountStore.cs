using AutoTranslator.Serialization;

namespace AutoTranslator.TextGeneration.Configuration;

public sealed class TextProviderAccountStore
{
    private const string ProfilesDirectoryName = "profiles";
    private const string ProvidersFileName = "providers.json";
    private const string ExampleFileName = "providers.example.json";

    private readonly string _rootDirectory;

    public TextProviderAccountStore(string rootDirectory)
    {
        _rootDirectory = rootDirectory;
    }

    public string ProvidersPath => Path.Combine(_rootDirectory, ProfilesDirectoryName, ProvidersFileName);

    public string ExamplePath => Path.Combine(_rootDirectory, ProfilesDirectoryName, ExampleFileName);

    public TextProviderAccountFile Load()
    {
        EnsureProfilesDirectory();

        if (!File.Exists(ProvidersPath))
        {
            EnsureExampleFile();
            return new TextProviderAccountFile();
        }

        string json = File.ReadAllText(ProvidersPath);
        TextProviderAccountFile? file = JsonDefaults.Deserialize<TextProviderAccountFile>(json);
        return file ?? new TextProviderAccountFile();
    }

    public bool TryGet(string providerId, out TextProviderAccount account)
    {
        TextProviderAccountFile file = Load();
        return file.Providers.TryGetValue(providerId, out account!);
    }

    private void EnsureProfilesDirectory()
    {
        Directory.CreateDirectory(Path.Combine(_rootDirectory, ProfilesDirectoryName));
    }

    private void EnsureExampleFile()
    {
        if (File.Exists(ExamplePath))
        {
            return;
        }

        File.WriteAllText(ExamplePath, """
        {
          "providers": {
            "deepseek": {
              "baseUrl": "https://api.deepseek.com/chat/completions",
              "model": "deepseek-chat",
              "apiKey": ""
            },
            "minimax": {
              "preset": "minimax",
              "baseUrl": "https://api.minimax.io/v1/chat/completions",
              "model": "MiniMax-M2.7-highspeed",
              "apiKey": "",
              "overrides": {
                "temperature": 0.1
              }
            }
          }
        }
        """);
    }
}
