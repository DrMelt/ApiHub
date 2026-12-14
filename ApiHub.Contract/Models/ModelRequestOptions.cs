using System.Text;
using System.Text.Json;
using ErrorOr;

namespace ApiHub.Contract.Models;

/// <summary>模型请求选项：合并到 OpenAI 兼容请求体的 JSON 对象，内容由提供商解释。</summary>
public sealed record ModelRequestOptions
{
    private static readonly string[] ReservedNames =
    [
        "model",
        "messages",
        "stream",
        "stream_options",
    ];

    private ModelRequestOptions(string json) => Json = json;

    /// <summary>规范化后的 JSON 对象文本，属性顺序与输入一致。</summary>
    public string Json
    {
        get;
    }

    /// <summary>解析并规范化 JSON 对象文本。拒绝空文本、非法 JSON、非对象根节点、保留键、重复键与非法工具结构。</summary>
    public static ErrorOr<ModelRequestOptions> Create(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Invalid("请求选项不能为空。");
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return Invalid("请求选项必须是 JSON 对象。");
            }

            ErrorOr<Success> valid = Validate(root);
            if (valid.IsError)
            {
                return valid.ErrorsOrEmptyList;
            }

            using MemoryStream stream = new();
            using (Utf8JsonWriter writer = new(stream))
            {
                root.WriteTo(writer);
            }

            return new ModelRequestOptions(Encoding.UTF8.GetString(stream.ToArray()));
        }
        catch (JsonException exception)
        {
            return Invalid($"请求选项不是合法 JSON：{exception.Message}");
        }
    }

    private static ErrorOr<Success> Validate(JsonElement root)
    {
        HashSet<string> names = new(StringComparer.OrdinalIgnoreCase);
        foreach (JsonProperty property in root.EnumerateObject())
        {
            if (!names.Add(property.Name))
            {
                return Duplicate(property.Name);
            }

            if (ReservedNames.Contains(property.Name, StringComparer.OrdinalIgnoreCase))
            {
                return Invalid($"请求选项不能包含 {property.Name}。");
            }

            if (string.Equals(property.Name, "tools", StringComparison.OrdinalIgnoreCase))
            {
                ErrorOr<Success> tools = ValidateTools(property.Value);
                if (tools.IsError)
                {
                    return tools;
                }
            }

            ErrorOr<Success> nested = ValidateNested(property.Value);
            if (nested.IsError)
            {
                return nested;
            }
        }

        return Result.Success;
    }

    private static ErrorOr<Success> ValidateNested(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                HashSet<string> names = new(StringComparer.OrdinalIgnoreCase);
                foreach (JsonProperty property in element.EnumerateObject())
                {
                    if (!names.Add(property.Name))
                    {
                        return Duplicate(property.Name);
                    }

                    ErrorOr<Success> nested = ValidateNested(property.Value);
                    if (nested.IsError)
                    {
                        return nested;
                    }
                }

                return Result.Success;
            case JsonValueKind.Array:
                foreach (JsonElement item in element.EnumerateArray())
                {
                    ErrorOr<Success> nested = ValidateNested(item);
                    if (nested.IsError)
                    {
                        return nested;
                    }
                }

                return Result.Success;
            default:
                return Result.Success;
        }
    }

    private static ErrorOr<Success> ValidateTools(JsonElement tools)
    {
        if (tools.ValueKind != JsonValueKind.Array)
        {
            return Invalid("请求选项 tools 必须是数组。");
        }

        foreach (JsonElement tool in tools.EnumerateArray())
        {
            if (tool.ValueKind != JsonValueKind.Object
                || !tool.TryGetProperty("type", out JsonElement type)
                || type.ValueKind != JsonValueKind.String
                || string.IsNullOrWhiteSpace(type.GetString()))
            {
                return Invalid("请求选项 tools 的每一项必须是带非空 type 的对象。");
            }
        }

        return Result.Success;
    }

    private static Error Duplicate(string name) =>
        Invalid($"请求选项含重复键 {name}。");

    private static Error Invalid(string description) =>
        Error.Validation("ModelRequestOptions.Invalid", description);
}