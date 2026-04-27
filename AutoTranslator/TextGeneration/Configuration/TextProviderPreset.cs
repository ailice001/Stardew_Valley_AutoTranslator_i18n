using System.Text.Json.Nodes;

namespace AutoTranslator.TextGeneration.Configuration;

public sealed class TextProviderPreset
{
    public string Id { get; init; } = "";

    public string DisplayName { get; init; } = "";

    public string Protocol { get; init; } = "";

    public string AuthType { get; init; } = "";

    public string ResponsePath { get; init; } = "";

    public JsonObject DefaultParameters { get; init; } = new();

    public string RecommendedRequestUrl { get; init; } = "";

    public string RequirementNote { get; init; } = "";

    public string ParameterRules { get; init; } = "";
}
