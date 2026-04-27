# AutoTranslator Newtonsoft.Json 移除评估与迁移计划

> 目标：删除 `lib/Newtonsoft.Json.dll` 引用，统一改用 .NET 自带 JSON 体系（`System.Text.Json` / `System.Text.Json.Nodes` / `System.Text.Json.Serialization`）。
> 当前阶段：只做分析和任务规划，不改代码。

## 1. 结论先行

可以迁移，而且值得迁移。

原因：

- 当前项目已经移除了 OpenAI SDK 和其他多余依赖，`Newtonsoft.Json.dll` 是剩余第三方依赖里最明显的一项。
- 项目目标框架是 `net6.0`，已经具备稳定可用的 `System.Text.Json`。
- 本项目主要是：
  - 配置文件读写
  - 字典 JSON 序列化/反序列化
  - Provider 请求体拼装
  - Provider 响应 JSON 路径读取
- 这些都可以用系统自带 JSON 完成。

但这不是“直接替换命名空间”级别的修改。

真正的工作量集中在：

- `JObject/JToken/JArray` 的替换
- `DeepClone()` 风格的参数合并逻辑替换
- `SelectToken()` 风格响应路径读取替换
- `profiles/providers.json` 中 `overrides` 的动态 JSON 结构替换

所以建议按模块分阶段迁移，而不是一次性全量平推。

## 2. 当前项目里的 Newtonsoft.Json 使用分布

### 2.1 简单 JSON 读写

这些替换成本低：

- `AutoTranslator/Prompts/TranslationPromptBuilder.cs`
  - `JsonConvert.SerializeObject(batchData)`
- `AutoTranslator/Workflow/BatchTranslationService.cs`
  - `DeserializeObject<Dictionary<string, string>>()`
- `AutoTranslator/I18n/I18nDocumentStore.cs`
  - `SerializeObject`
  - `DeserializeObject<Dictionary<string, string>>()`
- `AutoTranslator/I18n/I18nOutputWriter.cs`
  - `SerializeObject`
- `AutoTranslator/TextGeneration/Configuration/TextProviderAccountStore.cs`
  - `DeserializeObject<TextProviderAccountFile>()`

这一层大多数可以直接替换为：

- `JsonSerializer.Serialize(...)`
- `JsonSerializer.Deserialize<T>(...)`

### 2.2 动态 JSON 对象模型

这些是迁移重点：

- `AutoTranslator/TextGeneration/TextGenerationRequestBuilder.cs`
  - `JObject`
  - `JArray`
  - 请求体动态拼装
- `AutoTranslator/TextGeneration/Configuration/ResolvedTextProvider.cs`
  - `JObject`
  - `JToken`
  - 参数合并
  - override 解析
- `AutoTranslator/TextGeneration/Configuration/TextProviderPresetCatalog.cs`
  - `JObject`
  - 默认参数定义
- `AutoTranslator/TextGeneration/Configuration/ProviderDiagnosticsReporter.cs`
  - `JObject`
  - 参数打印
- `AutoTranslator/TextGeneration/Configuration/TextProviderPreset.cs`
  - `JObject DefaultParameters`
- `AutoTranslator/TextGeneration/Configuration/TextProviderAccount.cs`
  - `JObject Overrides`

这一层不能简单替换成 `JsonSerializer`；需要重新选择 JSON 数据模型。

### 2.3 JSON 响应路径读取

这是另一个迁移重点：

- `AutoTranslator/TextGeneration/TextGenerationResponseParser.cs`
  - `JToken.Parse`
  - `JArray`
  - 自定义路径读取逻辑

虽然当前没有直接调用 Newtonsoft 的 JSONPath 引擎，但底层仍然依赖 `JToken/JArray` 模型。

这一部分迁移后应改成基于 `JsonDocument` / `JsonElement` 的路径遍历。

## 3. Newtonsoft.Json 和 System.Text.Json 的区别

### 3.1 优势对比

#### Newtonsoft.Json 的优势

- 动态 JSON API 更成熟，`JObject/JToken/JArray` 使用非常顺手。
- 宽容度高，很多“脏 JSON”场景处理方便。
- 生态老、资料多、心智成本低。
- 对临时动态结构拼装特别方便。

#### System.Text.Json 的优势

- .NET 内置，无需额外 DLL。
- 性能更高，内存占用更低，尤其适合频繁序列化/反序列化。
- 部署更简单，减少第三方依赖和版本冲突。
- 与 `net6.0` 原生能力一致，更适合长期维护。

## 4. 对本项目来说，谁更方便

### 4.1 短期开发便利性

短期看，`Newtonsoft.Json` 更方便。

原因：

- 当前 Provider 配置层已经围绕 `JObject/JToken` 建起来了。
- `overrides` 这种“任意 JSON 参数透传”的场景，用 `JObject` 非常省事。
- 响应解析里对数组/对象混合路径读取，用 `JToken` 写起来更短。

### 4.2 中长期维护便利性

中长期看，`System.Text.Json` 更合适。

原因：

- 这个项目现在已经朝“尽量减少依赖、统一 HTTP、结构清晰”的方向重构。
- 留着 `Newtonsoft.Json.dll` 会和这个方向相冲突。
- 项目对 JSON 的需求其实没有复杂到必须依赖 Newtonsoft 的独占能力。
- 只要把“动态参数对象模型”和“响应路径读取器”重新整理一下，后面会更轻。

## 5. 本项目迁移后的推荐技术选型

建议不要只用一种 API，而是分层使用：

### 5.1 普通序列化/反序列化

使用：

- `System.Text.Json.JsonSerializer`

适用：

- `Dictionary<string, string>`
- `TextProviderAccountFile`
- `profiles/providers.json`
- i18n JSON 文件读写

### 5.2 动态参数对象模型

使用：

- `System.Text.Json.Nodes`
  - `JsonObject`
  - `JsonArray`
  - `JsonNode`

适用：

- `DefaultParameters`
- `Overrides`
- 请求体拼装
- 参数合并
- 诊断打印

原因：

- 这比直接硬写 `Utf8JsonWriter` 更容易维护。
- 结构上最接近原有 `JObject/JArray/JToken` 思路，迁移成本最低。

### 5.3 响应路径读取

使用：

- `JsonDocument`
- `JsonElement`
- 自定义路径遍历器

原因：

- 响应读取是只读场景，不需要可变节点模型。
- `JsonDocument` 适合高性能只读遍历。
- 当前项目的路径语法已经是自定义简化版，不需要完整 JSONPath。

## 6. 迁移风险

### 风险 1：配置覆盖语义变化

当前 `overrides` 是动态 JSON。

如果迁移时处理不好，可能出现：

- `temperature: 0` 被误判为空
- 数字被序列化成字符串
- `null` 与缺失字段语义混淆

这是高风险点。

### 风险 2：响应路径解析回归

当前支持的路径包括：

- `$.choices[0].message.content`
- `$.content[0].text`
- `$.candidates[0].content.parts[0].text`

如果 `JsonElement` 遍历逻辑不严谨，容易出现：

- 数组越界
- 对象属性缺失未正确返回 null
- 文本提取失败但异常信息不清晰

### 风险 3：请求体格式微妙变化

例如：

- 属性顺序变化通常不是问题，但某些供应商调试时会更难定位
- `number` / `string` / `bool` 类型如果被错误转换，供应商接口会直接 400

### 风险 4：配置文件兼容性

`profiles/providers.json` 目前是实际运行配置入口。

迁移后必须保证：

- 老文件不需要改格式
- `overrides` 仍然保持任意 JSON 对象能力

## 7. 迁移策略

建议采用“低风险分层迁移”。

### 阶段 1：先替换简单 JSON 读写

范围：

- `TranslationPromptBuilder`
- `BatchTranslationService`
- `I18nDocumentStore`
- `I18nOutputWriter`
- `TextProviderAccountStore`

目标：

- 先把 `JsonConvert.SerializeObject/DeserializeObject` 替换掉。
- 保留 `JObject/JToken` 层暂时不动。

价值：

- 先验证系统 JSON 在基础序列化层没有兼容问题。
- 降低第二阶段改动面。

### 阶段 2：重构动态参数模型

范围：

- `TextProviderPreset`
- `TextProviderAccount`
- `ResolvedTextProvider`
- `ProviderDiagnosticsReporter`
- `TextProviderPresetCatalog`
- `TextGenerationRequestBuilder`

目标：

- 用 `JsonObject/JsonNode/JsonArray` 替换 `JObject/JToken/JArray`
- 保留原有默认参数、override、merge 语义不变

这是最核心的一步。

### 阶段 3：重写响应解析器

范围：

- `TextGenerationResponseParser`

目标：

- 使用 `JsonDocument/JsonElement`
- 保持现有路径语法和异常信息质量

### 阶段 4：删除 Newtonsoft.Json 依赖

范围：

- 删除 `using Newtonsoft.Json*`
- 删除 `csproj` 引用
- 删除 `lib/Newtonsoft.Json.dll`

前提：

- 项目全量编译通过
- Release 构建通过
- 无残留 `Newtonsoft` 引用

## 8. 具体修改计划

### 任务 1：建立统一的 System.Text.Json 选项

新增一个统一配置入口，例如：

- `JsonSerializerOptions`

要求：

- 写入时保持缩进输出
- 反序列化大小写策略明确
- 不引入“自动忽略 0/false/null”的意外行为

### 任务 2：先完成字典和配置文件迁移

修改：

- i18n 读写
- prompt 中 JSON 文本生成
- provider 账户文件读取

验收：

- i18n 输出格式与当前兼容
- `profiles/providers.json` 可正常读取

### 任务 3：引入 `JsonNode` 参数模型

修改：

- `DefaultParameters: JObject -> JsonObject`
- `Overrides: JObject -> JsonObject`
- 参数合并逻辑改写

验收：

- `temperature = 0` 不丢失
- 数字和布尔类型保持原始类型
- 缺失字段与 null 区分明确

### 任务 4：重写请求体拼装器

修改：

- `TextGenerationRequestBuilder`

验收：

- `openai-chat`
- `anthropic-message`
- `google-gemini`

三种协议生成的 body 与当前语义一致

### 任务 5：重写响应解析器

修改：

- `TextGenerationResponseParser`

验收：

- 三条现有响应路径都能解析
- 错误响应时仍输出 provider、model、response path、snippet

### 任务 6：移除 Newtonsoft 引用

修改：

- `AutoTranslator.csproj`
- `lib/Newtonsoft.Json.dll`

验收：

- `rg "Newtonsoft\\.Json" AutoTranslator AutoTranslator.csproj` 无结果
- `dotnet build AutoTranslator.csproj -c Release` 成功

## 9. 建议的实施顺序

1. 先迁移简单序列化层。
2. 再迁移 Provider 参数模型。
3. 再迁移响应解析器。
4. 最后删除 DLL 和项目引用。

不要先删 DLL 再改代码。

## 10. 验收标准

最终必须满足：

- 不再引用 `Newtonsoft.Json.dll`
- `AutoTranslator.csproj` 不再包含 `Newtonsoft.Json` 引用
- `lib/Newtonsoft.Json.dll` 被删除
- `profiles/providers.json` 兼容当前格式
- `temperature=0` 等 override 不丢失
- 三类 Provider 请求体仍然正确
- 三类响应路径仍然正确解析
- `dotnet build AutoTranslator.csproj -c Release` 通过
- Release 输出目录不再依赖 Newtonsoft

## 11. 对当前任务的建议结论

建议执行这次替换，但要按阶段做。

不建议：

- 直接全局替换 `using`
- 一次性删 DLL 再补代码
- 把 `JsonNode` 和 `JsonDocument` 混成一套无边界写法

建议做法：

- `JsonSerializer` 负责普通对象和字典
- `JsonNode` 负责 Provider 动态参数
- `JsonDocument` 负责响应读取

这条路线改动边界清晰，最符合当前项目的重构方向。
