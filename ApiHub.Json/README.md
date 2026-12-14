# ApiHub.Json

ApiHub 的扩展包：把目录内容与 JSON 文本互转，用于落盘与加载。数据对象与目录契约见 [ApiHub.Contract](https://github.com/DrMelt/ApiHub/tree/main/ApiHub.Contract)。

## 用法

```csharp
using ApiHub.Catalogs;
using ApiHub.Json;
using ApiHub.Contract.Models;

string json = catalog.Contents.ToJson();
CatalogContents contents = CatalogJson.Parse(json).Value; // Value 只在 IsError 为 false 时取用
Catalog rebuilt = new(contents);
```

`catalog.Contents` 导出快照，`CatalogJson.Parse` 读回内容，`Catalog` 构造函数由内容装配目录。字段校验沿用 [ApiHub.Contract](https://github.com/DrMelt/ApiHub/tree/main/ApiHub.Contract) 的解析口，字段全部合法后再校验集合自一致性，不合法时以 [ErrorOr](https://www.nuget.org/packages/ErrorOr) 报出错误，不抛异常。本包只依赖 `ApiHub.Contract`，示例中的 `Catalog` 来自实现包 `ApiHub`。

## 格式

```json
{
  "providers": [
    { "providerName": "provider", "baseAddress": "https://example.com/v1", "apiKey": "sk-..." }
  ],
  "models": [
    {
      "modelName": "model",
      "providerName": "provider",
      "providerModelName": "model",
      "contextLength": 32768,
      "requestOptions": {
        "provider_field": true,
        "provider_options": { "enable": true }
      }
    }
  ]
}
```

`modelName` 是目录内的本地模型名，用于选择与引用，在目录内唯一；`providerModelName` 是请求提供商时使用的模型名。同一提供商模型名可以挂在多个提供商下，只要本地模型名不同。读取时缺少 `providerModelName` 则取 `modelName`，因此旧文件可直接使用。

`requestOptions` 是合并到 OpenAI 兼容请求体的 JSON 对象，缺失或为 null 表示没有。`tools` 必须是对象数组，每项带非空字符串 `type`；其余顶层键原样写入请求体。保留键 `model`、`messages`、`stream`、`stream_options` 由客户端控制，出现时拒绝。任意对象层级的键名重复均拒绝。未知顶层键保留，内容由提供商解释。导出时保留该字段，缺失时省略。字段规则由 `ModelRequestOptions.Create` 统一校验，目录读取与该类型构造使用同一入口。

读取时键名大小写不敏感，集合缺失或为 null 视为空集合，列表项为 null 视为非法，未知属性忽略，因此旧版本可读新增字段的文件。`contextLength` 可缺省或为 null，表示上下文未知；提供时必须大于 0。v0.2.1 导出的无 `contextLength` 文件可以直接读取。导出时提供商与模型按名序数排序，端点按 `Uri` 规范化，未知上下文省略该字段，文本形式可能与输入不同。

凭据以明文写入，落盘文件的访问权限由调用方控制。

## 许可

Apache-2.0