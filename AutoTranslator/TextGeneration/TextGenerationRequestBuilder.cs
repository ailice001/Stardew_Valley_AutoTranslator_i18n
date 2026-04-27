using System.Net.Http.Headers;
using System.Text;
using AutoTranslator.Serialization;
using AutoTranslator.TextGeneration.Configuration;
using System.Text.Json.Nodes;

namespace AutoTranslator.TextGeneration;

public sealed class TextGenerationRequestBuilder
{
    public HttpRequestMessage Build(ResolvedTextProvider provider, string prompt)
    {
        HttpRequestMessage request = new(HttpMethod.Post, provider.RequestUrl)
        {
            Content = new StringContent(
                BuildBody(provider, prompt).ToJsonString(JsonDefaults.WriteCompactOptions),
                Encoding.UTF8,
                "application/json")
        };

        ApplyAuthentication(request, provider);
        ApplyProtocolHeaders(request, provider);
        return request;
    }

    private static JsonObject BuildBody(ResolvedTextProvider provider, string prompt)
    {
        return provider.Protocol switch
        {
            "openai-chat" => BuildOpenAiChatBody(provider, prompt),
            "anthropic-message" => BuildAnthropicMessageBody(provider, prompt),
            "google-gemini" => BuildGoogleGeminiBody(provider, prompt),
            _ => throw new InvalidOperationException(
                $"Unsupported text generation protocol '{provider.Protocol}' for provider '{provider.ProviderId}'.")
        };
    }

    private static JsonObject BuildOpenAiChatBody(ResolvedTextProvider provider, string prompt)
    {
        JsonObject body = CloneParameters(provider);
        body["model"] = provider.Model;
        body["messages"] = new JsonArray
        {
            new JsonObject
            {
                ["role"] = "user",
                ["content"] = prompt
            }
        };
        return body;
    }

    private static JsonObject BuildAnthropicMessageBody(ResolvedTextProvider provider, string prompt)
    {
        JsonObject body = CloneParameters(provider);
        body["model"] = provider.Model;
        body["messages"] = new JsonArray
        {
            new JsonObject
            {
                ["role"] = "user",
                ["content"] = prompt
            }
        };
        return body;
    }

    private static JsonObject BuildGoogleGeminiBody(ResolvedTextProvider provider, string prompt)
    {
        JsonObject generationConfig = CloneParameters(provider);
        return new JsonObject
        {
            ["contents"] = new JsonArray
            {
                new JsonObject
                {
                    ["role"] = "user",
                    ["parts"] = new JsonArray
                    {
                        new JsonObject
                        {
                            ["text"] = prompt
                        }
                    }
                }
            },
            ["generationConfig"] = generationConfig
        };
    }

    private static JsonObject CloneParameters(ResolvedTextProvider provider)
    {
        return JsonDefaults.CloneObject(provider.Parameters);
    }

    private static void ApplyAuthentication(HttpRequestMessage request, ResolvedTextProvider provider)
    {
        switch (provider.AuthType)
        {
            case "bearer":
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", provider.ApiKey);
                break;
            case "x-api-key":
                request.Headers.Add("x-api-key", provider.ApiKey);
                break;
            case "x-goog-api-key":
                request.Headers.Add("x-goog-api-key", provider.ApiKey);
                break;
            case "none":
                break;
            default:
                throw new InvalidOperationException(
                    $"Unsupported auth type '{provider.AuthType}' for provider '{provider.ProviderId}'.");
        }
    }

    private static void ApplyProtocolHeaders(HttpRequestMessage request, ResolvedTextProvider provider)
    {
        if (provider.Protocol == "anthropic-message")
        {
            request.Headers.Add("anthropic-version", "2023-06-01");
        }
    }
}
