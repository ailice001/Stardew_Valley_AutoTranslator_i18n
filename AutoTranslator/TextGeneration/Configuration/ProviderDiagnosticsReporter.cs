using System.Globalization;
using System.Text.Json.Nodes;

namespace AutoTranslator.TextGeneration.Configuration;

public sealed class ProviderDiagnosticsReporter
{
    public IReadOnlyList<string> BuildReport(ResolvedTextProvider provider)
    {
        List<string> lines =
        [
            $"Provider: {provider.DisplayName}",
            $"Model: {provider.Model}",
            $"Request URL mode: {provider.EndpointMode}",
            $"Request URL: {provider.RequestUrl}",
            $"Protocol: {provider.Protocol}",
            $"Temperature: {GetParameterValue(provider.Parameters, "temperature", "(not set)")}",
            $"Requirement: {provider.RequirementNote}"
        ];

        if (!string.IsNullOrWhiteSpace(provider.ParameterRules))
        {
            lines.Add($"Parameter rules: {provider.ParameterRules}");
        }

        if (!string.IsNullOrWhiteSpace(provider.RecommendedRequestUrl))
        {
            lines.Add($"Recommended URL: {provider.RecommendedRequestUrl}");
        }

        foreach (string warning in provider.Warnings)
        {
            lines.Add($"Warning: {warning}");
        }

        return lines;
    }

    private static string GetParameterValue(JsonObject parameters, string name, string fallback)
    {
        return parameters.TryGetPropertyValue(name, out JsonNode? token) && token != null
            ? FormatNode(token)
            : fallback;
    }

    private static string FormatNode(JsonNode token)
    {
        if (token is JsonValue value)
        {
            if (value.TryGetValue<string>(out string? stringValue))
            {
                return stringValue ?? "";
            }

            if (value.TryGetValue<bool>(out bool boolValue))
            {
                return boolValue ? "true" : "false";
            }

            if (value.TryGetValue<int>(out int intValue))
            {
                return intValue.ToString(CultureInfo.InvariantCulture);
            }

            if (value.TryGetValue<long>(out long longValue))
            {
                return longValue.ToString(CultureInfo.InvariantCulture);
            }

            if (value.TryGetValue<double>(out double doubleValue))
            {
                return doubleValue.ToString(CultureInfo.InvariantCulture);
            }
        }

        return token.ToJsonString();
    }
}
