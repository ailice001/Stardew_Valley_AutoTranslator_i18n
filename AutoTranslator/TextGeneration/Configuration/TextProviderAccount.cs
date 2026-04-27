using System.Text.Json.Nodes;

namespace AutoTranslator.TextGeneration.Configuration;

public sealed class TextProviderAccount
{
    public string Preset { get; set; } = "";

    public string BaseUrl { get; set; } = "";

    public string Model { get; set; } = "";

    public string ApiKey { get; set; } = "";

    public string EndpointMode { get; set; } = "";

    public string Endpoint { get; set; } = "";

    public JsonObject Overrides { get; set; } = new();
}
