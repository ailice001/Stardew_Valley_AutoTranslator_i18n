# AutoTranslator 最终开发计划书 vFinal-3

> 对应设计：`design/plan_code_final_3.md`
> 目标：按最终命名体系、默认优先配置体系、完整请求 URL 优先 Provider 体系完成重构。

## 1. 开发目标

本次重构必须达成：

- 类和接口改为功能语义命名。
- `config.json` 使用默认优先原则。
- 供应商账号配置从 `config.json` 移到 `profiles/providers.json`。
- Provider 调用默认使用完整请求 URL，不强制 endpoint。
- 所有供应商通过统一 HTTP 文本生成客户端调用。
- 移除 OpenAI SDK 和未使用代码。
- `AutoTranslatorMod` 只保留 SMAPI 生命周期职责。

## 2. 重命名计划

### 阶段性重命名

| 当前文件 | 新文件 | 操作 |
|---|---|---|
| `AutoTranslator/ModEntry.cs` | `AutoTranslator/AutoTranslatorMod.cs` | 重写为入口类。 |
| `AutoTranslator/ModConfig.cs` | `AutoTranslator/TranslatorSettings.cs` | 重写配置对象。 |
| `AutoTranslator/IAIProvider.cs` | `AutoTranslator/TextGeneration/ITextGenerationClient.cs` | 替换接口。 |
| `AutoTranslator.Providers/AIProviderFactory.cs` | `AutoTranslator/TextGeneration/TextGenerationClientFactory.cs` | 替换工厂。 |
| `AutoTranslator.Providers/*.Provider.cs` | 删除 | 统一由 `HttpTextGenerationClient` 替代。 |

### 新增目录

```text
AutoTranslator/
  Runtime/
  Workflow/
  I18n/
  Prompts/
  TextGeneration/
  TextGeneration/Configuration/
  Infrastructure/
profiles/
```

验收：

- 新项目中不再出现 `IAIProvider`。
- 新业务代码不再依赖 `ModConfig`。
- 除兼容注释或迁移提示外，不再出现 `AIProvider` 命名。

## 3. 配置重构计划

### 阶段 1：实现 `TranslatorSettings`

任务：

- 新建 `TranslatorSettings`。
- 属性使用最终默认值：
  - `Provider = "deepseek"`
  - `FallbackProviders = ""`
  - `UseGeneralLocale = true`
  - `ForceTargetLanguage = ""`
  - `EnableSmartUpdates = true`
  - `ForceFullRetranslation = false`
  - `BatchSize = 20`
  - `CallDelayMs = 800`
  - `RetryOnFailure = true`
  - `VerboseLogging = false`
  - `ShowSkipMessages = false`
  - `PrintProviderDiagnostics = true`
- 删除旧 `ModConfig` 供应商字段。

验收：

- 新生成 `config.json` 不包含 `*ApiKey`、`*Model`、`*BaseUrl`。
- 所有默认配置不需要用户填写即可生成。

### 阶段 2：实现旧配置迁移提示

任务：

- 如果旧 `config.json` 中存在 `OpenAIApiKey`、`DeepSeekApiKey` 等字段，日志提示迁移到 `profiles/providers.json`。
- 不自动复制 API Key，避免错误写入或暴露密钥。

验收：

- 旧用户启动时能看到明确迁移说明。
- 新配置不会继续写回旧字段。

## 4. Provider 配置计划

### 阶段 3：实现 `profiles/providers.json`

任务：

- 新建 `profiles/providers.example.json`。
- 运行时读取 `profiles/providers.json`。
- 如果文件不存在，复制或生成 example，并提示用户填写。

示例：

```json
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
      "apiKey": ""
    }
  }
}
```

验收：

- 缺少 `providers.json` 时不崩溃。
- 缺少 API Key 时禁用翻译并输出具体路径。

### 阶段 4：实现 Preset

任务：

- 新建 `TextProviderPreset`。
- 新建 `TextProviderPresetCatalog`。
- 内置：
  - `openai`
  - `deepseek`
  - `minimax`
  - `kimi`
  - `qwen`
  - `siliconflow`
  - `glm`
  - `anthropic`
  - `gemini`
- 每个 preset 包含：
  - `Protocol`
  - `AuthType`
  - `ResponsePath`
  - `DefaultParameters`
  - `RecommendedRequestUrl`
  - `RequirementNote`
  - `ParameterRules`

验收：

- Preset 不包含 API Key。
- Preset 不强制 endpoint。
- DeepSeek 默认 `temperature=1.0`。
- MiniMax 默认 `temperature=0.1`。

### 阶段 5：实现配置合并

任务：

- 新建 `TextProviderAccount`。
- 新建 `TextProviderAccountStore`。
- 新建 `ResolvedTextProvider`。
- 合并顺序：

```text
TextProviderPreset < TextProviderAccount < overrides
```

验收：

- `overrides.temperature=0` 可覆盖 MiniMax 默认 `0.1`。
- `endpointMode` 缺省为 `direct`。
- `baseUrl` 缺失时报错。
- `model` 缺失时报错。
- `apiKey` 缺失时报错。

## 5. HTTP 文本生成计划

### 阶段 6：实现 `ITextGenerationClient`

任务：

- 新建接口：

```csharp
public interface ITextGenerationClient
{
    string ProviderId { get; }
    string DisplayName { get; }
    string Model { get; }
    Task<string> GenerateTextAsync(string prompt, CancellationToken cancellationToken);
}
```

验收：

- 翻译服务只依赖该接口。
- 接口不暴露 `apiKey`。

### 阶段 7：实现 URL 解析

任务：

- 在 `ResolvedTextProvider` 中计算 `RequestUrl`。
- 规则：

```text
direct: RequestUrl = baseUrl
append: RequestUrl = TrimEndSlash(baseUrl) + EnsureLeadingSlash(endpoint)
```

验收：

- DeepSeek 完整 URL 不追加 endpoint。
- SDK 风格 base URL 只有显式 append 才拼接。
- direct 模式填写 endpoint 时打印 warning。

### 阶段 8：实现 HTTP 请求构建

任务：

- 新建 `TextGenerationRequestBuilder`。
- 支持协议：
  - `openai-chat`
  - `anthropic-message`
  - `google-gemini`
- 支持认证：
  - Bearer
  - `x-api-key`
  - `x-goog-api-key`
- 参数合并：
  - preset 默认参数
  - `overrides`

验收：

- OpenAI-compatible body 包含 `model/messages/temperature`。
- Anthropic body 包含 `model/max_tokens/messages/temperature`，header 包含 `anthropic-version`。
- Gemini body 使用 `contents` 和 `generationConfig`。
- `temperature=0` 不被当成空值忽略。

### 阶段 9：实现 HTTP 响应解析

任务：

- 新建 `TextGenerationResponseParser`。
- 支持响应路径：
  - `$.choices[0].message.content`
  - `$.content[0].text`
  - `$.candidates[0].content.parts[0].text`
- 新建 `TextGenerationException` 包装 HTTP 失败。

验收：

- 响应路径错误时输出 provider、model、response path、响应片段。
- 404 错误提示检查 endpoint 是否重复拼接。

### 阶段 10：实现诊断打印

任务：

- 新建 `ProviderDiagnosticsReporter`。
- 当 `PrintProviderDiagnostics=true` 时输出：
  - Provider
  - Model
  - Protocol
  - Request URL mode
  - Request URL
  - Temperature
  - Requirement

验收：

- 启动日志能直接看到最终请求 URL。
- MiniMax 日志提示 `temperature=0` 失败时可用 `0.1`。

## 6. 翻译业务拆分计划

### 阶段 11：实现 Runtime 组装

任务：

- 新建 `AutoTranslatorRuntime`。
- 负责创建：
  - `TranslatorSettings`
  - `TextProviderAccountStore`
  - `TextGenerationClientFactory`
  - `TranslationWorkflow`
  - 文件服务
  - prompt 服务

验收：

- `AutoTranslatorMod` 中不直接 new 一堆业务类。

### 阶段 12：实现 i18n 文件服务

任务：

- 新建 `ModI18nCatalog`：扫描 `Mods/**/i18n`。
- 新建 `I18nDocumentStore`：读取源 JSON、已有译文、写入目标。
- 新建 `TranslationReviewStore`：保存失败批次、处理复核文件。

验收：

- 支持单文件模式：`i18n/en.json -> i18n/zh.json`。
- 支持文件夹模式：`i18n/default/*.json -> i18n/Zh/*.json`。
- 保持旧版 `forreview` 行为。

### 阶段 13：实现更新策略

任务：

- 新建 `TranslationUpdateMode`。
- 新建 `TranslationUpdatePlanner`。
- 支持：
  - `Skip`
  - `Full`
  - `Partial`

验收：

- 目标不存在为 Full。
- 源文件较新为 Partial。
- key 完整且时间未过期为 Skip。
- `ForceFullRetranslation=true` 时为 Full。

### 阶段 14：实现翻译流程

任务：

- 新建 `TranslationWorkflow`。
- 新建 `BatchTranslationService`。
- 新建 `TranslationPromptBuilder`。
- 支持 fallback。
- 支持批量失败后逐条重试。

验收：

- `SaveLoaded` 后能扫描并翻译。
- 批量翻译返回 JSON 能正确合并。
- 批量返回非 JSON 时保存到 review 并逐条重试。

## 7. 依赖和文件清理

删除：

```text
AutoTranslator/ModConfig.cs
AutoTranslator/IAIProvider.cs
AutoTranslator/ModEntry.cs
AutoTranslator.Providers/AIProviderFactory.cs
AutoTranslator.Providers/OpenAIProvider.cs
AutoTranslator.Providers/DeepSeekProvider.cs
AutoTranslator.Providers/AnthropicProvider.cs
AutoTranslator.Providers/GoogleProvider.cs
lib/OpenAI.dll
lib/System.ClientModel.dll
```

保留或调整：

```text
lib/StardewModdingAPI.dll
lib/Newtonsoft.Json.dll
AutoTranslator.csproj
```

`StardewModdingAPI.dll` 必须 `Private=false`。

## 8. 验收标准

编译：

```powershell
dotnet build AutoTranslator.csproj -c Release
```

必须满足：

- 0 error。
- 输出目录不包含 OpenAI SDK 依赖。
- 新代码中不再使用 `IAIProvider`。
- 新配置类为 `TranslatorSettings`。
- SMAPI 入口类为 `AutoTranslatorMod`。
- DeepSeek 完整 URL 不追加 endpoint。
- `endpointMode=append` 才拼接 endpoint。
- 启动日志打印 Provider、model、request URL、temperature。
- `config.json` 只含运行策略。
- `providers.json` 只含供应商账号、模型和显式覆盖。

## 9. 实施顺序

推荐顺序：

1. 新建 `TranslatorSettings` 和 `profiles/providers.example.json`。
2. 实现 TextGeneration 配置模型和 preset。
3. 实现 URL 解析、请求构建、响应解析。
4. 实现 `ITextGenerationClient` 和 `HttpTextGenerationClient`。
5. 替换旧 Provider 工厂。
6. 拆分 i18n 文件服务和更新策略。
7. 拆分批量翻译服务和 prompt 构建。
8. 精简并重命名 SMAPI 入口为 `AutoTranslatorMod`。
9. 删除旧文件和依赖。
10. Release 构建和 SMAPI 加载验证。

## 10. 风险控制

| 风险 | 处理 |
|---|---|
| SMAPI 找不到入口类 | 确保新类继承 `Mod` 且程序集只暴露一个有效入口。 |
| 旧 config 丢失 API Key | 不自动迁移密钥，只打印迁移指导，避免错误写入。 |
| endpoint 误拼接 | 默认 direct，并在日志中打印 resolved URL。 |
| 不同供应商响应格式变化 | 响应路径错误时输出响应片段，允许后续通过 preset 调整。 |
| 重构范围大 | 每阶段保持可编译，旧业务拆分前先打通 Provider 层。 |
