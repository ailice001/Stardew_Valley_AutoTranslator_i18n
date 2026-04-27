# AutoTranslator_IL

SMAPI mod for Stardew Valley i18n auto-translation. It scans installed mods, reads their `i18n` JSON files, sends untranslated text to a configured AI provider through plain HTTP, and writes translated locale files back to the mod folders.

星露谷物语 SMAPI 自动翻译插件。它会扫描已安装 Mod 的 `i18n` JSON 文件，通过统一 HTTP 请求调用你配置的 AI 供应商，并把译文写回对应语言文件。

## Features

- OpenAI-compatible providers: OpenAI, DeepSeek, MiniMax, Kimi, Qwen, SiliconFlow, GLM.
- Anthropic Messages API and Google Gemini request formats.
- Provider presets with minimal required config: `baseUrl`, `model`, `apiKey`.
- Default-first config: only override advanced fields when needed.
- Full request URL by default. `endpoint` is appended only when `endpointMode` is explicitly set to `append`.
- Smart update mode: skip up-to-date translations and only translate changed keys.
- Review workflow through `forreview` files.
- Fallback providers when the primary provider fails.

## Recent Updates

- Added runtime progress logs for task order and batch order, so long translation runs show what is currently being processed.
- Improved JSON parsing compatibility for mod source files and provider config files.
- Supported common JSON comment styles, including `//`, `/* ... */`, `/********* ... *********/`, and `#`.
- JSON load failures now report the exact file path and error message to help with debugging broken source files.
- Added an offline JSON comment parsing test mode for quick validation.

## 功能

- 支持 OpenAI 兼容接口：OpenAI、DeepSeek、MiniMax、Kimi、Qwen、SiliconFlow、GLM。
- 支持 Anthropic Messages API 和 Google Gemini 请求格式。
- 内置供应商预设，常用供应商只需要配置 `baseUrl`、`model`、`apiKey`。
- 默认优先配置：只有默认值不满足需求时才显式覆盖。
- 默认把 `baseUrl` 当作完整请求 URL。只有设置 `endpointMode: "append"` 时才拼接 `endpoint`。
- 智能更新：译文已是最新时跳过，只翻译新增或变更 key。
- 支持 `forreview` 复核文件流程。
- 主供应商失败时可自动尝试 fallback providers。

## 最近更新

- 增加运行时基础进度日志，包含任务序号和批次序号，方便长任务观察当前执行位置。
- 提升 JSON 解析兼容性，Mod 源文件和供应商配置文件都可以先清理注释再交给系统 JSON 解析器。
- 支持常见注释写法，包括 `//`、`/* ... */`、`/********* ... *********/` 和 `#`。
- JSON 读取失败时会打印具体文件路径和错误信息，方便定位坏文件。
- 新增离线 JSON 注释解析测试模式，便于快速验证兼容性。

## Installation

1. Install Stardew Valley and SMAPI.
2. Build this project:

   ```powershell
   dotnet build AutoTranslator.csproj -c Release
   ```

3. Copy the build output from `bin/Release/net6.0/` into a SMAPI mod folder, for example:

   ```text
   Stardew Valley/Mods/AutoTranslator/
   ```

4. Start the game once. The plugin will create its runtime config files if needed.
5. Edit `profiles/providers.json` and add your provider credentials.
6. Restart the game.

## 安装

1. 安装星露谷物语和 SMAPI。
2. 编译项目：

   ```powershell
   dotnet build AutoTranslator.csproj -c Release
   ```

3. 将 `bin/Release/net6.0/` 的输出复制到 SMAPI Mod 目录，例如：

   ```text
   Stardew Valley/Mods/AutoTranslator/
   ```

4. 启动游戏一次，插件会生成运行配置文件。
5. 编辑 `profiles/providers.json`，填入供应商账号信息。
6. 重启游戏。

## Configuration Files

### `config.json`

This file controls translation behavior. It does not store API keys.

```json
{
  "Provider": "deepseek",
  "FallbackProviders": "openai,minimax",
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

| Field | Description |
|---|---|
| `Provider` | Primary provider id in `profiles/providers.json`. |
| `FallbackProviders` | Comma-separated fallback provider ids. Tried after the primary provider fails. |
| `UseGeneralLocale` | Converts locale like `zh-CN` to `zh`. |
| `ForceTargetLanguage` | Non-empty value overrides the game locale, for example `zh` or `ja`. |
| `EnableSmartUpdates` | Skip already translated files and only translate changed keys. |
| `ForceFullRetranslation` | Re-translate every source key even when output exists. |
| `BatchSize` | Number of keys per model request. |
| `CallDelayMs` | Delay between requests and review-file operations. |
| `RetryOnFailure` | Save failed batches to `forreview` and retry keys one by one. |
| `VerboseLogging` | Print detailed progress logs. |
| `ShowSkipMessages` | Print skip reasons for mods without i18n or up-to-date files. |
| `PrintProviderDiagnostics` | Print final provider, model, URL, protocol, and temperature at startup. |

### `config.json` 中文说明

这个文件只控制翻译运行策略，不保存 API Key。

| 字段 | 说明 |
|---|---|
| `Provider` | 主供应商 ID，对应 `profiles/providers.json` 里的 key。 |
| `FallbackProviders` | 备用供应商 ID，逗号分隔。主供应商失败后依次尝试。 |
| `UseGeneralLocale` | 把 `zh-CN` 这类语言代码简化为 `zh`。 |
| `ForceTargetLanguage` | 非空时强制目标语言，例如 `zh` 或 `ja`。 |
| `EnableSmartUpdates` | 开启智能更新，只翻译新增或变更 key。 |
| `ForceFullRetranslation` | 强制重新翻译全部源 key。 |
| `BatchSize` | 每次请求发送的 key 数量。 |
| `CallDelayMs` | 请求和复核文件处理之间的等待时间。 |
| `RetryOnFailure` | 批量失败时保存到 `forreview` 并逐条重试。 |
| `VerboseLogging` | 打印详细进度日志。 |
| `ShowSkipMessages` | 打印跳过原因。 |
| `PrintProviderDiagnostics` | 启动时打印最终供应商、模型、URL、协议和 temperature。 |

### `profiles/providers.json`

This file stores provider accounts and model-level overrides. It is ignored by git because it contains secrets. Start from `profiles/providers.example.json`.

Minimal DeepSeek example:

```json
{
  "providers": {
    "deepseek": {
      "baseUrl": "https://api.deepseek.com/chat/completions",
      "model": "deepseek-chat",
      "apiKey": "YOUR_API_KEY"
    }
  }
}
```

MiniMax example with an explicit temperature override:

```json
{
  "providers": {
    "minimax": {
      "preset": "minimax",
      "baseUrl": "https://api.minimax.io/v1/chat/completions",
      "model": "MiniMax-M2.7-highspeed",
      "apiKey": "YOUR_API_KEY",
      "overrides": {
        "temperature": 0.1
      }
    }
  }
}
```

Append endpoint only when your provider requires SDK-style base URL plus endpoint:

```json
{
  "providers": {
    "custom-openai-compatible": {
      "preset": "openai",
      "baseUrl": "https://example.com/v1",
      "endpointMode": "append",
      "endpoint": "/chat/completions",
      "model": "my-model",
      "apiKey": "YOUR_API_KEY"
    }
  }
}
```

### `profiles/providers.json` 中文说明

这个文件保存供应商账号、模型和显式覆盖项。它包含密钥，默认被 git 忽略。可以从 `profiles/providers.example.json` 复制。

常用供应商通常只需要：

```json
{
  "baseUrl": "完整请求地址",
  "model": "模型名称",
  "apiKey": "你的 API Key"
}
```

高级字段：

| Field | Description | 中文说明 |
|---|---|---|
| `preset` | Built-in provider preset id. Defaults to provider id. | 内置预设 ID，默认使用供应商 key。 |
| `baseUrl` | Full request URL by default. | 默认作为完整请求 URL。 |
| `endpointMode` | `direct` or `append`. Default is `direct`. | `direct` 或 `append`，默认 `direct`。 |
| `endpoint` | Appended only when `endpointMode` is `append`. | 仅在 `append` 模式拼接。 |
| `model` | Model name sent to the provider. | 发送给供应商的模型名。 |
| `apiKey` | Provider API key. | 供应商密钥。 |
| `overrides` | JSON object merged into request parameters. | 请求参数覆盖项，例如 `temperature`。 |

## Built-In Presets

| Preset | Protocol | Default URL | Default temperature |
|---|---|---|---|
| `openai` | `openai-chat` | `https://api.openai.com/v1/chat/completions` | `0.1` |
| `deepseek` | `openai-chat` | `https://api.deepseek.com/chat/completions` | `1.0` |
| `minimax` | `openai-chat` | `https://api.minimax.io/v1/chat/completions` | `0.1` |
| `kimi` | `openai-chat` | `https://api.moonshot.ai/v1/chat/completions` | `0.3` |
| `qwen` | `openai-chat` | `https://dashscope.aliyuncs.com/compatible-mode/v1/chat/completions` | `0.1` |
| `siliconflow` | `openai-chat` | `https://api.siliconflow.com/v1/chat/completions` | `0.1` |
| `glm` | `openai-chat` | `https://api.z.ai/api/paas/v4/chat/completions` | `1.0` |
| `anthropic` | `anthropic-message` | `https://api.anthropic.com/v1/messages` | `0.1` |
| `gemini` | `google-gemini` | `https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent` | `0.1` |

## Translation Output

Single-file i18n:

```text
SomeMod/i18n/en.json -> SomeMod/i18n/zh.json
```

Folder i18n:

```text
SomeMod/i18n/default/*.json -> SomeMod/i18n/Zh/*.json
```

Failed batches are saved under:

```text
SomeMod/forreview/
```

After editing review files, restart or reload the save; AutoTranslator will process matching files and remove them after success.

## Troubleshooting

| Symptom | What to check |
|---|---|
| Provider returns 404 | Check whether `baseUrl` is already the full request URL. Do not set `endpointMode: "append"` unless required. |
| No translation happens | Check `profiles/providers.json`, `Provider`, and missing `apiKey` logs. |
| JSON parse fails | Check whether the source file contains unsupported JSON structure. Common comments are supported, but malformed syntax and invalid root types still fail with a file-specific error log. |
| Output is too creative | Lower `temperature` in `overrides`; MiniMax usually works well at `0.1`. |
| Translation skipped | Disable `EnableSmartUpdates` or set `ForceFullRetranslation` to `true`. |
| Need detailed startup info | Set `PrintProviderDiagnostics` and `VerboseLogging` to `true`. |

## Developer Docs

See [`docs/API.md`](docs/API.md) for the code map, interface contracts, and troubleshooting-oriented module index.
