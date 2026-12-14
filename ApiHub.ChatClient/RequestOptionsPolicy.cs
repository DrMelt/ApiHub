using System.ClientModel;
using System.ClientModel.Primitives;
using System.Text;
using System.Text.Json;
using ApiHub.Contract.Models;

namespace ApiHub.ChatClient;

/// <summary>在 SDK 生成请求体之后把模型请求选项合并到 Chat Completions 请求 JSON，tools 并入已有数组，其余顶层键覆盖同名字段。</summary>
internal sealed class RequestOptionsPolicy : PipelinePolicy
{
    private readonly JsonElement _requestOptions;
    private readonly JsonElement _tools;
    private readonly bool _hasTools;
    private readonly bool _shouldApply;

    /// <summary>解析请求选项并预取工具数组。</summary>
    internal RequestOptionsPolicy(ModelRequestOptions requestOptions)
    {
        using JsonDocument document = JsonDocument.Parse(requestOptions.Json);
        _requestOptions = document.RootElement.Clone();

        bool hasFields = false;
        foreach (JsonProperty property in _requestOptions.EnumerateObject())
        {
            if (IsTools(property.Name))
            {
                _tools = property.Value.Clone();
                _hasTools = _tools.ValueKind == JsonValueKind.Array && _tools.GetArrayLength() > 0;
                continue;
            }

            hasFields = true;
        }

        _shouldApply = _hasTools || hasFields;
    }

    /// <inheritdoc/>
    public override void Process(PipelineMessage message, IReadOnlyList<PipelinePolicy> pipeline, int currentIndex)
    {
        Apply(message);
        ProcessNext(message, pipeline, currentIndex);
    }

    /// <inheritdoc/>
    public override ValueTask ProcessAsync(PipelineMessage message, IReadOnlyList<PipelinePolicy> pipeline, int currentIndex)
    {
        Apply(message);
        return ProcessNextAsync(message, pipeline, currentIndex);
    }

    private void Apply(PipelineMessage message)
    {
        if (!_shouldApply)
        {
            return;
        }

        PipelineRequest request = message.Request;
        BinaryContent? content = request.Content;
        if (content is null)
        {
            return;
        }

        using MemoryStream stream = new();
        content.WriteTo(stream, message.CancellationToken);
        if (!TryMerge(stream.ToArray(), out byte[] merged))
        {
            return;
        }

        request.Content = BinaryContent.CreateJson(Encoding.UTF8.GetString(merged));
    }

    private bool TryMerge(byte[] body, out byte[] merged)
    {
        merged = body;

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(body);
        }
        catch (JsonException)
        {
            return false;
        }

        using (document)
        {
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            HashSet<string> bodyNames = new(StringComparer.OrdinalIgnoreCase);
            foreach (JsonProperty property in root.EnumerateObject())
            {
                bodyNames.Add(property.Name);
            }

            using MemoryStream stream = new();
            using (Utf8JsonWriter writer = new(stream))
            {
                writer.WriteStartObject();
                bool toolsWritten = false;
                foreach (JsonProperty property in root.EnumerateObject())
                {
                    if (IsTools(property.Name))
                    {
                        WriteTools(writer, property.Name, property.Value);
                        toolsWritten = true;
                        continue;
                    }

                    if (TryGetOption(property.Name, out JsonElement option))
                    {
                        writer.WritePropertyName(property.Name);
                        option.WriteTo(writer);
                        continue;
                    }

                    property.WriteTo(writer);
                }

                if (!toolsWritten && _hasTools)
                {
                    WriteTools(writer, "tools", default);
                }

                foreach (JsonProperty property in _requestOptions.EnumerateObject())
                {
                    if (IsTools(property.Name) || bodyNames.Contains(property.Name))
                    {
                        continue;
                    }

                    property.WriteTo(writer);
                }

                writer.WriteEndObject();
            }

            merged = stream.ToArray();
            return true;
        }
    }

    private void WriteTools(Utf8JsonWriter writer, string name, JsonElement existing)
    {
        writer.WritePropertyName(name);
        writer.WriteStartArray();
        if (existing.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement tool in existing.EnumerateArray())
            {
                tool.WriteTo(writer);
            }
        }

        if (_hasTools)
        {
            foreach (JsonElement tool in _tools.EnumerateArray())
            {
                tool.WriteTo(writer);
            }
        }

        writer.WriteEndArray();
    }

    private bool TryGetOption(string name, out JsonElement value)
    {
        foreach (JsonProperty property in _requestOptions.EnumerateObject())
        {
            if (!IsTools(property.Name) && string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private static bool IsTools(string name) =>
        string.Equals(name, "tools", StringComparison.OrdinalIgnoreCase);
}