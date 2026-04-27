# AutoTranslator 最终详细设计方案 vFinal-3

> 本版整合 `Interface.md`、`plan_code_1.md`、`plan_code_1_ex.md`、`plan_code_final.md`、`plan_code_final_1.md`、`plan_code_final_2.md`。
> 目标：完成最终命名体系、默认优先配置体系、完整请求 URL 优先的 Provider 体系，以及可实施的重构设计。

## 1. 最终结论

最终方案采用：

```text
SMAPI Entry
  -> Runtime Composition
  -> Translation Workflow
  -> I18n File Services
  -> Prompt Builder
  -> Text Generation Client
  -> HTTP Provider Presets
```

核心原则：

- 所有类、接口和配置对象改为和功能需求直接相关的业务名称。
- `config.json` 使用默认优先原则，常规用户只改少量显式字段。
- API 调用默认使用完整请求 URL，`endpoint` 默认为空，不自动追加。
- 常用供应商通过内置 preset 提供协议、认证、请求体、响应路径和默认参数。
- `providers.json` 只保存用户自己的 `baseUrl`、`model`、`apiKey` 和必要覆盖。
- 移除 OpenAI SDK、本地 SDK Provider、未使用配置和重复代码。

## 2. 命名体系重构

### 2.1 命名原则

旧代码命名主要来自反编译和早期实现：

- `ModConfig`：只说明它是 mod 配置，但没有表达配置内容。
- `IAIProvider`：范围过大，AI 可以是图像、语音、嵌入，不等于文本生成翻译。
- `ModEntry`：只说明入口，不说明这个 mod 做什么。
- `AIProviderFactory`：工厂名字泛泛，而且旧实现只返回具体 Provider 类。

新命名必须表达真实职责：

- 配置的是翻译运行行为，就叫 `TranslatorSettings`。
- 调用的是文本生成 API，就叫 `ITextGenerationClient`。
- SMAPI 模组入口负责自动翻译，就叫 `AutoTranslatorMod`。
- 创建 HTTP 文本生成客户端，就叫 `TextGenerationClientFactory`。

### 2.2 旧名到新名映射

| 旧名称 | 新名称 | 类型 | 说明 |
|---|---|---|---|
| `ModEntry` | `AutoTranslatorMod` | class | SMAPI 入口类，表达模组职责。 |
| `ModConfig` | `TranslatorSettings` | class | `config.json` 对应的运行设置。 |
| `IAIProvider` | `ITextGenerationClient` | interface | 统一文本生成 API 调用接口。 |
| `AIProviderFactory` | `TextGenerationClientFactory` | class | 根据配置创建主客户端和 fallback 客户端。 |
| `OpenAIProvider` | 删除 | class | 由 preset + HTTP 客户端覆盖。 |
| `DeepSeekProvider` | 删除 | class | 由 preset + HTTP 客户端覆盖。 |
| `AnthropicProvider` | 删除 | class | 由 protocol renderer 覆盖。 |
| `GoogleProvider` | 删除 | class | 由 protocol renderer 覆盖。 |
| `UpdateMode` | `TranslationUpdateMode` | enum | 翻译更新模式。 |
| `TranslationOrchestrator` | `TranslationWorkflow` | class | 负责完整翻译流程编排。 |
| `TranslationService` | `BatchTranslationService` | class | 负责批量翻译、重试、fallback。 |
| `I18nScanner` | `ModI18nCatalog` | class | 发现所有可翻译 i18n 目录。 |
| `I18nRepository` | `I18nDocumentStore` | class | 读写 i18n JSON 文件。 |
| `ReviewFileService` | `TranslationReviewStore` | class | 管理失败和人工复核文件。 |
| `UpdatePlanner` | `TranslationUpdatePlanner` | class | 计算 Skip/Full/Partial。 |
| `PromptBuilder` | `TranslationPromptBuilder` | class | 生成批量和单条翻译 prompt。 |
| `ProviderPreset` | `TextProviderPreset` | record | 文本生成供应商默认协议配置。 |
| `ProviderPresetRegistry` | `TextProviderPresetCatalog` | class | 内置供应商 preset 目录。 |
| `UserProviderConfig` | `TextProviderAccount` | class | 用户配置的供应商账号和模型。 |
| `ResolvedProviderConfig` | `ResolvedTextProvider` | class | 合并 preset、账号、覆盖后的最终调用配置。 |
| `ProviderConfigStore` | `TextProviderAccountStore` | class | 读取 `profiles/providers.json`。 |
| `ProfileDrivenProviderClient` | `HttpTextGenerationClient` | class | 统一 HTTP 文本生成客户端。 |
| `HttpRequestRenderer` | `TextGenerationRequestBuilder` | class | 按 protocol 生成 HTTP 请求。 |
| `HttpResponseExtractor` | `TextGenerationResponseParser` | class | 从响应中提取文本。 |
| `ProviderRequirementPrinter` | `ProviderDiagnosticsReporter` | class | 启动时打印模型、URL、参数要求。 |

### 2.3 SMAPI 入口类说明

`AutoTranslatorMod : StardewModdingAPI.Mod` 是唯一保留 SMAPI 框架耦合的类。

职责仅限：

- 读取 `TranslatorSettings`。
- 调用 `AutoTranslatorRuntime` 组装服务。
- 注册 `SaveLoaded` 事件。
- 在 unload 或异常时释放资源。

它不直接：

- 读取 API Key。
- 拼 HTTP 请求。
- 扫描 i18n。
- 写 JSON。
- 构建 prompt。

## 3. 最终目录结构

```text
AutoTranslator/
  AutoTranslatorMod.cs
  TranslatorSettings.cs

  Runtime/
    AutoTranslatorRuntime.cs

  Workflow/
    TranslationWorkflow.cs
    BatchTranslationService.cs
    TranslationUpdatePlanner.cs
    TranslationUpdateMode.cs
    TranslationJob.cs
    TranslationBatchResult.cs

  I18n/
    ModI18nCatalog.cs
    I18nDocumentStore.cs
    TranslationReviewStore.cs
    I18nFolder.cs
    I18nDocument.cs

  Prompts/
    TranslationPromptBuilder.cs
    TranslationPromptOptions.cs

  TextGeneration/
    ITextGenerationClient.cs
    TextGenerationClientFactory.cs
    HttpTextGenerationClient.cs
    TextGenerationRequestBuilder.cs
    TextGenerationResponseParser.cs
    TextGenerationException.cs

  TextGeneration/Configuration/
    TextProviderPreset.cs
    TextProviderPresetCatalog.cs
    TextProviderAccount.cs
    TextProviderAccountStore.cs
    ResolvedTextProvider.cs
    ProviderDiagnosticsReporter.cs

  Infrastructure/
    JsonFileStore.cs
    DelayPolicy.cs
    SmapiLog.cs

profiles/
  providers.example.json
  providers.json
```

## 4. 配置设计

### 4.1 `TranslatorSettings` 对应 `config.json`

`config.json` 只保存运行策略。所有属性都有默认值，显式填写才覆盖默认值。

```json
{
  "Provider": "deepseek",
  "FallbackProviders": "",
  "UseGeneralLocale": true,
  "ForceTargetLanguage": "",
  "EnableSmartUpdates": true,
  "ForceFullRetranslation": false,
  "BatchSize": 20,
  "CallDelayMs": 800,
  "RetryOnFailure": true,
  "VerboseLogging": false,
  "ShowSkipMessages": false,
  "PrintProviderDiagnostics": true
}
```

属性说明：

| 属性 | 默认值 | 显式覆盖用途 |
|---|---|---|
| `Provider` | `deepseek` | 选择 `providers.json` 里的账号 id。 |
| `FallbackProviders` | 空 | 逗号分隔备用账号 id，默认不启用 fallback。 |
| `UseGeneralLocale` | `true` | `zh-CN` 默认取 `zh`；需要完整地区代码时设 `false`。 |
| `ForceTargetLanguage` | 空 | 强制目标语言，例如 `zh`、`ja`。 |
| `EnableSmartUpdates` | `true` | 默认增量更新。 |
| `ForceFullRetranslation` | `false` | 显式要求全量重翻。 |
| `BatchSize` | `20` | 翻译批次大小。 |
| `CallDelayMs` | `800` | 批次间延迟。 |
| `RetryOnFailure` | `true` | 批量失败后逐条重试。 |
| `VerboseLogging` | `false` | 输出详细日志。 |
| `ShowSkipMessages` | `false` | 输出跳过原因。 |
| `PrintProviderDiagnostics` | `true` | 启动时打印供应商调用要求。 |

删除旧属性：

- `OpenAIApiKey`
- `DeepSeekApiKey`
- `AnthropicApiKey`
- `GoogleApiKey`
- `OpenAIModel`
- `DeepSeekModel`
- `AnthropicModel`
- `GoogleModel`
- `OpenAIBaseUrl`
- `DeepSeekBaseUrl`
- `AnthropicBaseUrl`
- `GoogleBaseUrl`
- `Model`
- `UseEnhancedPromptsForStructuredData`
- `TranslateGameAssets`
- `TranslateContentPatcher`

### 4.2 `profiles/providers.json`

供应商账号和模型放在独立文件里，避免 `config.json` 膨胀。

常规配置只需要：

```json
{
  "providers": {
    "deepseek": {
      "baseUrl": "https://api.deepseek.com/chat/completions",
      "model": "deepseek-chat",
      "apiKey": "sk-..."
    },
    "minimax": {
      "preset": "minimax",
      "baseUrl": "https://api.minimax.io/v1/chat/completions",
      "model": "MiniMax-M2.7-highspeed",
      "apiKey": "eyJ..."
    },
    "kimi": {
      "preset": "kimi",
      "baseUrl": "https://api.moonshot.ai/v1/chat/completions",
      "model": "kimi-k2.5",
      "apiKey": "sk-..."
    }
  }
}
```

字段规则：

- `preset` 可省略，省略时使用账号 id 查找内置 preset。
- `baseUrl` 默认是完整 HTTP 请求 URL。
- `model` 必填，无代码默认值。
- `apiKey` 必填，除非 preset 明确允许匿名本地服务。
- `endpoint` 默认空。
- `endpointMode` 默认 `direct`。
- `overrides` 只在需要覆盖默认参数时填写。

### 4.3 默认优先与显式覆盖

最终配置合并顺序：

```text
TextProviderPreset 默认协议和默认参数
  < TextProviderAccount 的 baseUrl/model/apiKey/preset
  < TextProviderAccount.overrides
  = ResolvedTextProvider
```

示例：MiniMax 将 temperature 从默认 `0.1` 改成 `0`：

```json
{
  "providers": {
    "minimax": {
      "preset": "minimax",
      "baseUrl": "https://api.minimax.io/v1/chat/completions",
      "model": "MiniMax-M2.7-highspeed",
      "apiKey": "eyJ...",
      "overrides": {
        "temperature": 0
      }
    }
  }
}
```

示例：使用 SDK 风格 base URL，显式启用 endpoint：

```json
{
  "providers": {
    "deepseek-sdk-style": {
      "preset": "deepseek",
      "baseUrl": "https://api.deepseek.com",
      "model": "deepseek-chat",
      "apiKey": "sk-...",
      "endpointMode": "append",
      "endpoint": "/chat/completions"
    }
  }
}
```

## 5. Provider URL 规则

默认规则：

```text
endpointMode 缺省或 direct:
  requestUrl = baseUrl

endpointMode = append:
  requestUrl = TrimEndSlash(baseUrl) + EnsureLeadingSlash(endpoint)
```

约束：

- 不自动追加 `/chat/completions`。
- 不根据 preset 自动改变 URL。
- `endpointMode=append` 时 `endpoint` 必填。
- `endpointMode=direct` 且填写 `endpoint` 时，忽略 endpoint 并打印 warning。
- 404 错误必须打印 resolved URL，并提示检查 endpoint 是否重复拼接。

这样 DeepSeek、Gemini、Anthropic、OpenAI-compatible 都能用完整请求 URL 明确表达。

## 6. 内置 Preset

`TextProviderPresetCatalog` 只保存协议默认，不保存用户模型和密钥。

| Preset | Protocol | Auth | Response Path | 默认参数 | 推荐完整 URL |
|---|---|---|---|---|---|
| `openai` | `openai-chat` | Bearer | `$.choices[0].message.content` | `temperature=0.1` | `https://api.openai.com/v1/chat/completions` |
| `deepseek` | `openai-chat` | Bearer | `$.choices[0].message.content` | `temperature=1.0` | `https://api.deepseek.com/chat/completions` |
| `minimax` | `openai-chat` | Bearer | `$.choices[0].message.content` | `temperature=0.1` | `https://api.minimax.io/v1/chat/completions` |
| `kimi` | `openai-chat` | Bearer | `$.choices[0].message.content` | `temperature=0.3` | `https://api.moonshot.ai/v1/chat/completions` |
| `qwen` | `openai-chat` | Bearer | `$.choices[0].message.content` | `temperature=0.1` | `https://dashscope.aliyuncs.com/compatible-mode/v1/chat/completions` |
| `siliconflow` | `openai-chat` | Bearer | `$.choices[0].message.content` | `temperature=0.1` | `https://api.siliconflow.com/v1/chat/completions` |
| `glm` | `openai-chat` | Bearer | `$.choices[0].message.content` | `temperature=1.0` | `https://api.z.ai/api/paas/v4/chat/completions` |
| `anthropic` | `anthropic-message` | `x-api-key` | `$.content[0].text` | `temperature=0.1,max_tokens=4096` | `https://api.anthropic.com/v1/messages` |
| `gemini` | `google-gemini` | `x-goog-api-key` | `$.candidates[0].content.parts[0].text` | `temperature=0.1` | `https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent` |

## 7. 接口设计

### 7.1 `ITextGenerationClient`

```csharp
public interface ITextGenerationClient
{
    string ProviderId { get; }
    string DisplayName { get; }
    string Model { get; }

    Task<string> GenerateTextAsync(string prompt, CancellationToken cancellationToken);
}
```

接口只表达“输入 prompt，输出文本”。它不关心翻译语言、不构建 prompt，也不暴露 API Key。

### 7.2 `BatchTranslationService`

职责：

- 按 `BatchSize` 分批。
- 调用 `TranslationPromptBuilder` 生成 prompt。
- 调用主 `ITextGenerationClient`。
- 失败时按 `FallbackProviders` 尝试备用客户端。
- JSON 解析失败时保存到 `TranslationReviewStore`。
- 单条重试失败时保存原文。

### 7.3 `TranslationPromptBuilder`

负责所有 prompt 文案，Provider 不再拼翻译指令。

批量 prompt 必须要求：

- 自动识别源语言。
- 翻译到目标语言。
- 保留 `$query`、`{{...}}`、`%s`、`%d`、`{0}`、`:token:` 等占位符。
- 返回同 key 的 JSON。
- 不输出解释文本。

## 8. 运行流程

```mermaid
flowchart TD
    A["SMAPI 加载 AutoTranslator"] --> B["AutoTranslatorMod.Entry"]
    B --> C["读取 TranslatorSettings"]
    C --> D["AutoTranslatorRuntime 组装服务"]
    D --> E["TextProviderAccountStore 读取 providers.json"]
    E --> F["TextGenerationClientFactory 解析 Provider"]
    F --> G["ProviderDiagnosticsReporter 打印模型和 URL 要求"]
    G --> H["注册 SaveLoaded"]
    H --> I["玩家加载存档"]
    I --> J["TranslationWorkflow.StartAsync"]
    J --> K["ModI18nCatalog 扫描 i18n"]
    K --> L["I18nDocumentStore 加载源文本和已有译文"]
    L --> M["TranslationUpdatePlanner 判断更新模式"]
    M -->|Skip| N["跳过"]
    M -->|Full/Partial| O["BatchTranslationService 分批翻译"]
    O --> P["ITextGenerationClient.GenerateTextAsync"]
    P --> Q["TextGenerationRequestBuilder 构建 HTTP"]
    Q --> R["HttpClient 请求完整 URL"]
    R --> S["TextGenerationResponseParser 提取文本"]
    S --> T["合并译文并写回"]
```

## 9. 依赖清理

删除：

- `lib/OpenAI.dll`
- `lib/System.ClientModel.dll`
- `OpenAIProvider.cs`
- `DeepSeekProvider.cs`
- `AnthropicProvider.cs`
- `GoogleProvider.cs`
- `AIProviderFactory.cs`
- `IAIProvider.cs`

保留：

- `StardewModdingAPI.dll` 编译引用，`Private=false`。
- `Newtonsoft.Json`，用于兼容当前 JSON 行为和响应路径解析。

## 10. 诊断日志要求

当 `PrintProviderDiagnostics=true`：

```text
[AutoTranslator] Provider: DeepSeek
[AutoTranslator] Model: deepseek-chat
[AutoTranslator] Request URL mode: direct
[AutoTranslator] Request URL: https://api.deepseek.com/chat/completions
[AutoTranslator] Protocol: openai-chat
[AutoTranslator] Temperature: 1.0
[AutoTranslator] Requirement: baseUrl is treated as the full HTTP request URL by default. endpoint is only used when endpointMode=append.
```

错误日志必须包含：

- provider id
- display name
- model
- request URL
- endpoint mode
- HTTP status code
- 响应片段
- 针对 404 的 endpoint 提示

## 11. 参考来源

- DeepSeek API Docs: https://api-docs.deepseek.com/
- OpenAI Chat API: https://platform.openai.com/docs/api-reference/chat
- MiniMax API Docs: https://platform.minimax.io/docs/api-reference/text-chat
- Kimi API Docs: https://platform.kimi.ai/docs/api/chat
- 阿里百炼 OpenAI Chat API: https://help.aliyun.com/zh/model-studio/qwen-api-via-openai-chat-completions
- SiliconFlow Chat Completions: https://docs.siliconflow.com/en/api-reference/chat-completions/chat-completions
- Z.AI Chat Completion: https://docs.z.ai/api-reference/llm/chat-completion
- Anthropic API Overview: https://platform.claude.com/docs/en/api/overview
- Google Gemini API: https://ai.google.dev/api
