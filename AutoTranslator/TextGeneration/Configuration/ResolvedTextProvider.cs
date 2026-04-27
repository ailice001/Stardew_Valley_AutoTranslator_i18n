using System.Text.Json.Nodes;
using AutoTranslator.Serialization;

namespace AutoTranslator.TextGeneration.Configuration;

public sealed class ResolvedTextProvider
{
    public string ProviderId { get; init; } = "";

    public string DisplayName { get; init; } = "";

    public string Protocol { get; init; } = "";

    public string AuthType { get; init; } = "";

    public string ResponsePath { get; init; } = "";

    public string RequestUrl { get; init; } = "";

    public string EndpointMode { get; init; } = "";

    public string Model { get; init; } = "";

    public string ApiKey { get; init; } = "";

    public JsonObject Parameters { get; init; } = new();

    public string RecommendedRequestUrl { get; init; } = "";

    public string RequirementNote { get; init; } = "";

    public string ParameterRules { get; init; } = "";

    public IReadOnlyList<string> Warnings { get; init; } = [];

    public static ResolvedTextProvider Create(
        string providerId,
        TextProviderAccount account,
        TextProviderPresetCatalog presets)
    {
        string presetId = string.IsNullOrWhiteSpace(account.Preset) ? providerId : account.Preset.Trim();
        TextProviderPreset preset = presets.GetRequired(presetId);

        ValidateRequired(providerId, "baseUrl", account.BaseUrl);
        ValidateRequired(providerId, "model", account.Model);
        ValidateRequired(providerId, "apiKey", account.ApiKey);

        List<string> warnings = [];
        string endpointMode = string.IsNullOrWhiteSpace(account.EndpointMode)
            ? "direct"
            : account.EndpointMode.Trim().ToLowerInvariant();

        string requestUrl = ResolveRequestUrl(providerId, account.BaseUrl, account.Endpoint, endpointMode, warnings);
        JsonObject overrides = account.Overrides ?? new JsonObject();
        JsonObject parameters = MergeParameters(preset.DefaultParameters, overrides);
        string responsePath = ResolveStringOverride(overrides, "responsePath", preset.ResponsePath);

        return new ResolvedTextProvider
        {
            ProviderId = providerId,
            DisplayName = preset.DisplayName,
            Protocol = preset.Protocol,
            AuthType = preset.AuthType,
            ResponsePath = responsePath,
            RequestUrl = requestUrl,
            EndpointMode = endpointMode,
            Model = account.Model.Trim(),
            ApiKey = account.ApiKey,
            Parameters = parameters,
            RecommendedRequestUrl = preset.RecommendedRequestUrl,
            RequirementNote = preset.RequirementNote,
            ParameterRules = preset.ParameterRules,
            Warnings = warnings
        };
    }

    private static void ValidateRequired(string providerId, string fieldName, string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException(
                $"Provider '{providerId}' is missing required field '{fieldName}' in profiles/providers.json.");
        }
    }

    private static string ResolveRequestUrl(
        string providerId,
        string baseUrl,
        string endpoint,
        string endpointMode,
        List<string> warnings)
    {
        if (endpointMode == "direct")
        {
            if (!string.IsNullOrWhiteSpace(endpoint))
            {
                warnings.Add(
                    $"Provider '{providerId}' is using endpointMode=direct; endpoint '{endpoint}' will be ignored.");
            }

            return baseUrl.Trim();
        }

        if (endpointMode == "append")
        {
            if (string.IsNullOrWhiteSpace(endpoint))
            {
                throw new InvalidOperationException(
                    $"Provider '{providerId}' uses endpointMode=append but endpoint is empty.");
            }

            return CombineUrl(baseUrl, endpoint);
        }

        throw new InvalidOperationException(
            $"Provider '{providerId}' has unsupported endpointMode '{endpointMode}'. Use 'direct' or 'append'.");
    }

    private static string CombineUrl(string baseUrl, string endpoint)
    {
        return $"{baseUrl.Trim().TrimEnd('/')}/{endpoint.Trim().TrimStart('/')}";
    }

    private static JsonObject MergeParameters(JsonObject defaults, JsonObject overrides)
    {
        JsonObject merged = JsonDefaults.CloneObject(defaults);

        foreach (KeyValuePair<string, JsonNode?> property in overrides)
        {
            if (string.IsNullOrWhiteSpace(property.Key) || IsReservedOverride(property.Key))
            {
                continue;
            }

            merged[property.Key] = JsonDefaults.CloneNode(property.Value);
        }

        return merged;
    }

    private static string ResolveStringOverride(JsonObject overrides, string name, string fallback)
    {
        if (!overrides.TryGetPropertyValue(name, out JsonNode? token) || token == null)
        {
            return fallback;
        }

        string? value = token.GetValue<string>();
        return string.IsNullOrWhiteSpace(value) ? fallback : value;
    }

    private static bool IsReservedOverride(string name)
    {
        return name.Equals("responsePath", StringComparison.OrdinalIgnoreCase)
            || name.Equals("auth", StringComparison.OrdinalIgnoreCase)
            || name.Equals("endpoint", StringComparison.OrdinalIgnoreCase)
            || name.Equals("endpointMode", StringComparison.OrdinalIgnoreCase);
    }
}
