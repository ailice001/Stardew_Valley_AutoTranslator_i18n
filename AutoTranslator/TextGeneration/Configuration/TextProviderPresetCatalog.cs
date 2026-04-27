using System.Text.Json.Nodes;

namespace AutoTranslator.TextGeneration.Configuration;

public sealed class TextProviderPresetCatalog
{
    private readonly Dictionary<string, TextProviderPreset> _presets;

    private TextProviderPresetCatalog(IEnumerable<TextProviderPreset> presets)
    {
        _presets = presets.ToDictionary(preset => preset.Id, StringComparer.OrdinalIgnoreCase);
    }

    public static TextProviderPresetCatalog CreateDefault()
    {
        return new TextProviderPresetCatalog(
        [
            OpenAiCompatible("openai", "OpenAI", "https://api.openai.com/v1/chat/completions", 0.1,
                "Use the full Chat Completions HTTP request URL by default."),
            OpenAiCompatible("deepseek", "DeepSeek", "https://api.deepseek.com/chat/completions", 1.3,
                "Use the full HTTP request URL by default. Do not append /chat/completions unless endpointMode=append is explicitly enabled."),
            OpenAiCompatible("minimax", "MiniMax", "https://api.minimax.io/v1/chat/completions", 0.1,
                "MiniMax OpenAI-compatible mode uses Bearer auth and chat completions format. If temperature=0 is rejected by the API, use 0.1."),
            OpenAiCompatible("kimi", "Kimi", "https://api.moonshot.ai/v1/chat/completions", 0.3,
                "Use the full Moonshot/Kimi Chat Completions HTTP request URL by default."),
            OpenAiCompatible("qwen", "Qwen", "https://dashscope.aliyuncs.com/compatible-mode/v1/chat/completions", 0.1,
                "Use the full Alibaba Model Studio compatible-mode Chat Completions URL for your region."),
            OpenAiCompatible("siliconflow", "SiliconFlow", "https://api.siliconflow.com/v1/chat/completions", 0.1,
                "Use the full SiliconFlow Chat Completions HTTP request URL by default."),
            OpenAiCompatible("glm", "GLM", "https://api.z.ai/api/paas/v4/chat/completions", 1.0,
                "Use the full Z.AI/GLM Chat Completion HTTP request URL by default."),
            new TextProviderPreset
            {
                Id = "anthropic",
                DisplayName = "Anthropic",
                Protocol = "anthropic-message",
                AuthType = "x-api-key",
                ResponsePath = "$.content[0].text",
                DefaultParameters = new JsonObject
                {
                    ["temperature"] = 0.1,
                    ["max_tokens"] = 4096
                },
                RecommendedRequestUrl = "https://api.anthropic.com/v1/messages",
                RequirementNote = "Use the full Anthropic Messages API URL. The request must include anthropic-version: 2023-06-01.",
                ParameterRules = "temperature is optional; max_tokens is required by Anthropic Messages API."
            },
            new TextProviderPreset
            {
                Id = "gemini",
                DisplayName = "Google Gemini",
                Protocol = "google-gemini",
                AuthType = "x-goog-api-key",
                ResponsePath = "$.candidates[0].content.parts[0].text",
                DefaultParameters = new JsonObject
                {
                    ["temperature"] = 0.1
                },
                RecommendedRequestUrl = "https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent",
                RequirementNote = "Use the full Gemini generateContent URL, including the model name in the URL.",
                ParameterRules = "temperature is sent in generationConfig."
            }
        ]);
    }

    public TextProviderPreset GetRequired(string id)
    {
        if (_presets.TryGetValue(id, out TextProviderPreset? preset))
        {
            return preset;
        }

        throw new InvalidOperationException($"Unknown text provider preset '{id}'.");
    }

    public bool TryGet(string id, out TextProviderPreset preset)
    {
        return _presets.TryGetValue(id, out preset!);
    }

    public IReadOnlyCollection<TextProviderPreset> GetAll()
    {
        return _presets.Values;
    }

    private static TextProviderPreset OpenAiCompatible(
        string id,
        string displayName,
        string recommendedRequestUrl,
        double temperature,
        string requirementNote)
    {
        return new TextProviderPreset
        {
            Id = id,
            DisplayName = displayName,
            Protocol = "openai-chat",
            AuthType = "bearer",
            ResponsePath = "$.choices[0].message.content",
            DefaultParameters = new JsonObject
            {
                ["temperature"] = temperature
            },
            RecommendedRequestUrl = recommendedRequestUrl,
            RequirementNote = requirementNote,
            ParameterRules = "temperature controls translation randomness; lower values reduce model drift."
        };
    }
}
