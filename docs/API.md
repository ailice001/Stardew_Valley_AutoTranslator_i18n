# AutoTranslator Developer Interface Map

This document is designed for progressive disclosure. Start from the quick locator table, then open only the module section related to the bug or feature you are changing.

本文档按渐进式披露设计。先看快速定位表，再只展开与当前问题相关的模块，减少后续 AI 或开发者需要读取的上下文。

## Quick Locator

| Need / 需求 | Start here / 入口 | Related files / 相关文件 |
|---|---|---|
| SMAPI lifecycle, startup logs | `AutoTranslatorMod` | `AutoTranslator/AutoTranslatorMod.cs` |
| Runtime composition | `AutoTranslatorRuntime` | `AutoTranslator/Runtime/*` |
| User runtime settings | `TranslatorSettings` | `AutoTranslator/TranslatorSettings.cs` |
| Provider account loading | `TextProviderAccountStore` | `AutoTranslator/TextGeneration/Configuration/*` |
| Provider defaults and request URL rules | `TextProviderPresetCatalog`, `ResolvedTextProvider` | `AutoTranslator/TextGeneration/Configuration/*` |
| HTTP request body and auth headers | `TextGenerationRequestBuilder` | `AutoTranslator/TextGeneration/TextGenerationRequestBuilder.cs` |
| HTTP response extraction | `TextGenerationResponseParser` | `AutoTranslator/TextGeneration/TextGenerationResponseParser.cs` |
| Primary/fallback generation | `TextGenerationClientSet` | `AutoTranslator/TextGeneration/TextGenerationClientSet.cs` |
| Per-directory workflow context | `TranslationDirectoryContext` | `AutoTranslator/Workflow/TranslationDirectoryContext.cs` |
| Batch translation and retry | `BatchTranslationService` | `AutoTranslator/Workflow/BatchTranslationService.cs` |
| i18n source/output files | `I18nDocumentStore`, `I18nOutputWriter` | `AutoTranslator/I18n/*` |
| Review files | `TranslationReviewStore` | `AutoTranslator/I18n/TranslationReviewStore.cs` |
| Mod i18n directory scan | `ModI18nCatalog` | `AutoTranslator/I18n/ModI18nCatalog.cs` |
| Prompt text | `TranslationPromptBuilder` | `AutoTranslator/Prompts/TranslationPromptBuilder.cs` |
| Smart update mode | `TranslationUpdatePlanner` | `AutoTranslator/Workflow/TranslationUpdatePlanner.cs` |

## Runtime Flow

```text
SMAPI Entry
  -> AutoTranslatorMod.Entry
  -> AutoTranslatorRuntime.Create
  -> TextGenerationClientFactory.Create
  -> TextGenerationClientSet(primary + fallbacks)
  -> SaveLoaded event
  -> TranslationWorkflow.TranslateModI18nFilesAsync
  -> ModI18nCatalog.FindEntries
  -> TranslationReviewStore.ProcessReviewFilesAsync
  -> I18nDocumentStore.LoadSourceDictionary
  -> TranslationUpdatePlanner.GetUpdateMode
  -> BatchTranslationService.TranslateAsync
  -> I18nOutputWriter.Write
  -> I18nDocumentStore.WriteToFolderOutput or single-file write
```

## Public Configuration Surface

### `TranslatorSettings`

Location: `AutoTranslator/TranslatorSettings.cs`

Purpose: SMAPI `config.json` model. It contains runtime strategy only, not provider secrets.

Properties:

| Property | Meaning |
|---|---|
| `Provider` | Primary provider id. |
| `FallbackProviders` | Comma-separated fallback provider ids. |
| `UseGeneralLocale` | Convert region locale to general language. |
| `ForceTargetLanguage` | Override game locale. |
| `EnableSmartUpdates` | Enable skip/partial update logic. |
| `ForceFullRetranslation` | Ignore smart update and translate all keys. |
| `BatchSize` | Keys per batch request. |
| `CallDelayMs` | Delay between requests. |
| `RetryOnFailure` | Save failed output and retry individual keys. |
| `VerboseLogging` | Detailed progress logs. |
| `ShowSkipMessages` | Logs for skipped mods/files. |
| `PrintProviderDiagnostics` | Startup provider diagnostics. |

### `profiles/providers.json`

Runtime path: `<mod root>/profiles/providers.json`

Shape:

```json
{
  "providers": {
    "deepseek": {
      "preset": "deepseek",
      "baseUrl": "https://api.deepseek.com/chat/completions",
      "endpointMode": "direct",
      "endpoint": "",
      "model": "deepseek-chat",
      "apiKey": "",
      "overrides": {
        "temperature": 1.0
      }
    }
  }
}
```

Merge order:

```text
TextProviderPreset < TextProviderAccount < overrides
```

Important URL rule:

```text
endpointMode missing/direct: RequestUrl = baseUrl
endpointMode append:         RequestUrl = TrimEndSlash(baseUrl) + EnsureLeadingSlash(endpoint)
```

## Text Generation Interfaces

### `ITextGenerationClient`

Location: `AutoTranslator/TextGeneration/ITextGenerationClient.cs`

Contract:

```csharp
public interface ITextGenerationClient
{
    string ProviderId { get; }
    string DisplayName { get; }
    string Model { get; }
    Task<string> GenerateTextAsync(string prompt, CancellationToken cancellationToken);
}
```

Use this interface anywhere code needs model output. It intentionally hides API keys and provider-specific HTTP details.

### `TextGenerationClientSet`

Location: `AutoTranslator/TextGeneration/TextGenerationClientSet.cs`

Purpose:

- Holds `Primary`, `Fallbacks`, and startup `Diagnostics`.
- Implements `ITextGenerationClient`.
- `GenerateTextAsync` tries the primary provider first, then configured fallbacks in order.

Change this file when fallback routing behavior changes.

### `HttpTextGenerationClient`

Location: `AutoTranslator/TextGeneration/HttpTextGenerationClient.cs`

Purpose:

- Sends one HTTP request to one resolved provider.
- Delegates body/header construction to `TextGenerationRequestBuilder`.
- Delegates response extraction to `TextGenerationResponseParser`.
- Throws `TextGenerationException` for HTTP and parse failures.

## Provider Configuration Internals

### `TextProviderPresetCatalog`

Location: `AutoTranslator/TextGeneration/Configuration/TextProviderPresetCatalog.cs`

Purpose: Built-in provider defaults.

When adding a provider:

1. Add a `TextProviderPreset`.
2. Choose protocol: `openai-chat`, `anthropic-message`, or `google-gemini`.
3. Set `AuthType`.
4. Set `ResponsePath`.
5. Set default parameters such as `temperature`.
6. Add README docs if it is user-facing.

### `ResolvedTextProvider`

Location: `AutoTranslator/TextGeneration/Configuration/ResolvedTextProvider.cs`

Purpose:

- Applies preset/account/override merge.
- Validates `baseUrl`, `model`, and `apiKey`.
- Computes final `RequestUrl`.
- Carries protocol, auth, response path, and merged parameters.

Inspect this file first for bugs involving endpoint duplication, missing API key errors, or override precedence.

### `TextProviderAccountStore`

Location: `AutoTranslator/TextGeneration/Configuration/TextProviderAccountStore.cs`

Purpose:

- Reads `profiles/providers.json`.
- Ensures `profiles/providers.example.json` exists.
- Returns provider accounts by id.

Do not put API keys in `config.json`.

## Translation Workflow Modules

### `AutoTranslatorMod`

Location: `AutoTranslator/AutoTranslatorMod.cs`

Current responsibility:

- Read `TranslatorSettings`.
- Initialize runtime.
- Subscribe to SMAPI `SaveLoaded`.
- Resolve target locale.
- Create and invoke `TranslationWorkflow`.

This class should stay thin. Do not add file scanning, HTTP calls, or translation business logic here.

### `TranslationWorkflow`

Location: `AutoTranslator/Workflow/TranslationWorkflow.cs`

Purpose:

- Coordinate the end-to-end translation process after `SaveLoaded`.
- Ask `ModI18nCatalog` for i18n directories.
- Process review files.
- Load source dictionaries.
- Choose update mode.
- Invoke `BatchTranslationService`.
- Write single-file or folder output.

Bug locator:

- End-to-end translation order issues: start here.
- Wrong skip/full/partial handoff: inspect this class and `TranslationUpdatePlanner`.
- Output write path issues: inspect `I18nOutputWriter` and `I18nDocumentStore`.

### `TranslationDirectoryContext`

Location: `AutoTranslator/Workflow/TranslationDirectoryContext.cs`

Purpose:

- Hold one i18n directory's derived runtime context.
- Normalize relative path, output directory, output file, folder/single-file mode, and capitalized locale.
- Reduce repeated path and mode parameters flowing through `TranslationWorkflow`.

### `ModI18nCatalog`

Location: `AutoTranslator/I18n/ModI18nCatalog.cs`

Purpose:

- Scan `Mods/*` directories.
- Find nested `i18n` folders.
- Optionally list mods without `i18n` for skip logs.

### `I18nDocumentStore`

Location: `AutoTranslator/I18n/I18nDocumentStore.cs`

Purpose:

- Read JSON dictionaries.
- Load source dictionaries from single-file or `default/*.json` layout.
- Load existing translated output for partial update.
- Write folder-mode output.

Supported layouts:

```text
i18n/en.json                -> i18n/<locale>.json
i18n/default/*.json         -> i18n/<CapitalizedLocale>/*.json
```

### `I18nOutputWriter`

Location: `AutoTranslator/I18n/I18nOutputWriter.cs`

Purpose:

- Write final translated dictionaries.
- Route single-file output and folder output.
- Log output success and write failures.
- Keep JSON serialization and folder output result handling outside `TranslationWorkflow`.

Bug locator:

- Output file not written: inspect this class first.
- Folder output logs or write errors are confusing: inspect this class and `FolderOutputWriteResult`.

### `TranslationReviewStore`

Location: `AutoTranslator/I18n/TranslationReviewStore.cs`

Purpose:

- Process `forreview` files.
- Merge JSON review files into translated output.
- Translate text review files using `TranslationPromptBuilder.BuildSingleRetryPrompt`.
- Delete review files after successful processing.

Bug locator:

- Wrong language or unprompted review output: inspect this class and `TranslationPromptBuilder`.
- Review files not consumed: inspect filename pattern `rel_locale_*.*`.

### `TranslationUpdatePlanner`

Location: `AutoTranslator/Workflow/TranslationUpdatePlanner.cs`

Purpose:

- Return `Full`, `Partial`, or `Skip`.
- Uses source modification time and existing translated output.

### `BatchTranslationService`

Location: `AutoTranslator/Workflow/BatchTranslationService.cs`

Purpose:

- Split source keys by `settings.BatchSize`.
- Build batch prompts.
- Parse batch JSON.
- Save bad JSON to `forreview`.
- Retry keys one by one when enabled.

Bug locator:

- Batch size ignored: inspect `TranslateAsync`.
- Bad JSON not saved: inspect `HandleBatchFailure`.
- Fallbacks not used: inspect whether this receives `TextGenerationClientSet`, not `Primary`.

## Prompt Contract

Location: `AutoTranslator/Prompts/TranslationPromptBuilder.cs`

Current prompts:

- `BuildBatchPrompt(Dictionary<string,string>, targetLanguage)`
- `BuildSingleRetryPrompt(text, targetLanguage)`

Hard requirements:

- Preserve placeholders and tokens.
- Return valid JSON for batch mode.
- Return plain text for single retry mode.

## Common Fault Index

| Symptom | Likely file |
|---|---|
| 404 from provider | `ResolvedTextProvider`, `profiles/providers.json` |
| Wrong auth header | `TextGenerationRequestBuilder`, `TextProviderPresetCatalog` |
| Response path not found | `TextGenerationResponseParser`, preset `ResponsePath` |
| Fallback not used | `TextGenerationClientSet`, `AutoTranslatorMod` injection site |
| Translation is skipped unexpectedly | `TranslationUpdatePlanner`, `I18nDocumentStore` |
| Review `.txt` output is not translated | `TranslationReviewStore`, `TranslationPromptBuilder` |
| Folder output missing keys | `I18nDocumentStore.WriteToFolderOutput` |
| Config has old API key fields | migrate from old `ModConfig` to `TranslatorSettings` and `profiles/providers.json` |

## Extension Checklist

When adding a provider:

1. Add or reuse a preset in `TextProviderPresetCatalog`.
2. Confirm request protocol in `TextGenerationRequestBuilder`.
3. Confirm response path in `TextGenerationResponseParser`.
4. Add a sample to `profiles/providers.example.json` if it is common.
5. Update `README.md` preset table.
6. Build with `dotnet build AutoTranslator.csproj -c Release`.

When changing translation behavior:

1. Start in `BatchTranslationService`.
2. Check prompt changes in `TranslationPromptBuilder`.
3. Check source/output persistence in `I18nDocumentStore`.
4. Keep `AutoTranslatorMod` thin.
5. Build after each logical step.
