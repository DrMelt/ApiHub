# ApiHub.ChatClient

由提供商定义或模型连接信息建立 OpenAI 兼容客户端。数据对象与目录契约见 [ApiHub.Contract](https://github.com/DrMelt/ApiHub/tree/main/ApiHub.Contract)。

## 用法

```csharp
using ApiHub.ChatClient;
using ApiHub.Contract.Models;
using Microsoft.Extensions.AI;

IChatClient client = connection.CreateChatClient();
```

`connection` 由目录的 `FindModelConnection` 取得，含本地模型名、提供商模型名、提供商名、端点、凭据与可选的模型上下文、模型请求选项。也可由提供商定义与提供商模型名建立：`provider.CreateChatClient(providerModelName)`，该入口不携带模型上下文与模型请求选项。请求使用提供商模型名。返回直连模型的裸 `IChatClient`，中间件由调用方自行叠加。上下文已知时由连接建立的客户端携带模型上下文，调用方可用 `client.GetService<ModelContextLength>()` 取得，用于会话历史裁剪与 token 预算；上下文未知时该服务为 null，调用方需自行决定回退策略。

## 模型请求选项

`ModelConnection.RequestOptions` 非空时，客户端在 OpenAI SDK 生成请求体之后、发送之前合并选项：

- `tools` 数组：并入请求体现有的 `tools` 数组，调用方的函数工具与多个供应商工具全部保留。
- 其余顶层键：按忽略大小写匹配请求体现有键并覆盖，未匹配的顶层键原样追加到请求体顶层。
- `model`、`messages`、`stream`、`stream_options` 由客户端控制，创建请求选项时拒绝。
- 调用方的 `ChatOptions` 与 `ChatOptions.RawRepresentationFactory` 先由 SDK 转换为请求体，模型请求选项随后应用。

通用示例：

```json
{
  "provider_field": true,
  "provider_options": { "enable": true },
  "tools": [
    { "type": "provider_tool", "provider_tool_options": { "enable": true } }
  ]
}
```

字段名与取值由提供商文档给出。本包只做请求体合并，不维护供应商字段说明，也不校验供应商语义。`tools` 的每个元素必须是带非空字符串 `type` 的对象，由 `ModelRequestOptions.Create` 校验，目录读取复用该入口。

本包只依赖 `ApiHub.Contract`，不需要目录实现包 `ApiHub`。

## 许可

Apache-2.0