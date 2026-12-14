#pragma warning disable SCME0001
using System.ClientModel.Primitives;
using System.Net;
using System.Text;
using System.Text.Json;
using ApiHub.Contract.Models;
using ApiHub.Tests.Fixture;
using Microsoft.Extensions.AI;
using ChatCompletionOptions = OpenAI.Chat.ChatCompletionOptions;
using ChatTool = OpenAI.Chat.ChatTool;

namespace ApiHub.ChatClient.Tests;

public class RequestOptionsTests
{
    private const string BaseAddress = "http://127.0.0.1:11434/v1";

    private const string CompletionResponse = """
        {
          "id": "chatcmpl-1",
          "object": "chat.completion",
          "created": 0,
          "model": "qwen3",
          "choices": [
            {
              "index": 0,
              "message": { "role": "assistant", "content": "ok" },
              "finish_reason": "stop"
            }
          ]
        }
        """;

    private const string StreamingResponse =
        "data: {\"id\":\"chatcmpl-1\",\"object\":\"chat.completion.chunk\",\"created\":0,\"model\":\"qwen3\",\"choices\":[{\"index\":0,\"delta\":{\"role\":\"assistant\",\"content\":\"ok\"},\"finish_reason\":null}]}\n\n" +
        "data: [DONE]\n\n";

    [Fact]
    public async Task 非流式请求合并顶层字段与工具()
    {
        ModelRequestOptions requestOptions = TestData.RequestOptions("""
            { "enable_search": true, "thinking": { "type": "enabled" }, "tools": [{ "type": "deepseek_web_search" }] }
            """);

        using JsonDocument request = await CaptureAsync(requestOptions);

        JsonElement root = request.RootElement;
        Assert.True(root.GetProperty("enable_search").GetBoolean());
        Assert.Equal("enabled", root.GetProperty("thinking").GetProperty("type").GetString());
        Assert.Equal("deepseek_web_search", root.GetProperty("tools")[0].GetProperty("type").GetString());
        Assert.Equal("qwen3", root.GetProperty("model").GetString());
    }

    [Fact]
    public async Task 函数工具与模型工具全部保留()
    {
        AIFunction function = AIFunctionFactory.Create(() => "ok", "test_function");
        ChatOptions chatOptions = new() { Tools = [function] };
        ModelRequestOptions requestOptions = TestData.RequestOptions("""
            { "tools": [{ "type": "deepseek_web_search" }, { "type": "deepseek_read_url" }] }
            """);

        using JsonDocument request = await CaptureAsync(requestOptions, chatOptions);

        JsonElement tools = request.RootElement.GetProperty("tools");
        Assert.Equal(3, tools.GetArrayLength());
        Assert.Contains(tools.EnumerateArray(), tool => tool.GetProperty("type").GetString() == "function");
        Assert.Contains(tools.EnumerateArray(), tool => tool.GetProperty("type").GetString() == "deepseek_web_search");
        Assert.Contains(tools.EnumerateArray(), tool => tool.GetProperty("type").GetString() == "deepseek_read_url");
    }

    [Fact]
    public async Task 流式请求合并顶层字段与工具()
    {
        ModelRequestOptions requestOptions = TestData.RequestOptions("""
            { "enable_search": true, "tools": [{ "type": "deepseek_web_search" }] }
            """);

        using JsonDocument request = await CaptureAsync(requestOptions, streaming: true);

        JsonElement root = request.RootElement;
        Assert.True(root.GetProperty("stream").GetBoolean());
        Assert.True(root.GetProperty("enable_search").GetBoolean());
        Assert.Equal("deepseek_web_search", root.GetProperty("tools")[0].GetProperty("type").GetString());
    }

    [Fact]
    public async Task 顶层字段覆盖调用方同名设置()
    {
        ChatOptions chatOptions = new() { Temperature = 0.8f };
        ModelRequestOptions requestOptions = TestData.RequestOptions("""{ "Temperature": 0.2 }""");

        using JsonDocument request = await CaptureAsync(requestOptions, chatOptions);

        JsonElement root = request.RootElement;
        Assert.False(root.TryGetProperty("Temperature", out _));
        Assert.Equal(0.2f, root.GetProperty("temperature").GetSingle());
    }

    [Fact]
    public async Task 调用方原始选项与工具保留()
    {
        ChatCompletionOptions raw = new();
        raw.Patch.Set("$.caller_field"u8, true);
        raw.Tools.Add(ChatTool.CreateFunctionTool("raw_function", "raw", BinaryData.FromString("""{"type":"object"}""")));
        ChatOptions chatOptions = new() { RawRepresentationFactory = _ => raw };
        ModelRequestOptions requestOptions = TestData.RequestOptions("""
            { "tools": [{ "type": "deepseek_web_search" }] }
            """);

        using JsonDocument request = await CaptureAsync(requestOptions, chatOptions);

        JsonElement root = request.RootElement;
        Assert.True(root.GetProperty("caller_field").GetBoolean());
        JsonElement tools = root.GetProperty("tools");
        Assert.Equal(2, tools.GetArrayLength());
        Assert.Contains(tools.EnumerateArray(), tool => tool.GetProperty("type").GetString() == "function");
        Assert.Contains(tools.EnumerateArray(), tool => tool.GetProperty("type").GetString() == "deepseek_web_search");
    }

    [Fact]
    public async Task 特殊字符顶层键保持为顶层键()
    {
        ModelRequestOptions requestOptions = TestData.RequestOptions("""
            { "provider.options": [1, 2], "a[0]": true }
            """);

        using JsonDocument request = await CaptureAsync(requestOptions);

        JsonElement root = request.RootElement;
        Assert.Equal(2, root.GetProperty("provider.options").GetArrayLength());
        Assert.True(root.GetProperty("a[0]").GetBoolean());
    }

    private static async Task<JsonDocument> CaptureAsync(
        ModelRequestOptions requestOptions,
        ChatOptions? chatOptions = null,
        bool streaming = false)
    {
        using CapturingHandler handler = new(streaming);
        using HttpClient httpClient = new(handler);
        using HttpClientPipelineTransport transport = new(httpClient);
        using IChatClient client = ChatClientFactory.CreateChatClient(
            TestData.ProviderModelName("qwen3"),
            TestData.Endpoint(BaseAddress),
            TestData.Key("sk"),
            requestOptions,
            transport);
        ChatMessage message = new(ChatRole.User, "hi");

        if (streaming)
        {
            await foreach (ChatResponseUpdate update in client.GetStreamingResponseAsync([message], chatOptions)
                .ConfigureAwait(false))
            {
            }
        }
        else
        {
            await client.GetResponseAsync([message], chatOptions).ConfigureAwait(false);
        }

        return JsonDocument.Parse(handler.RequestBody);
    }

    private sealed class CapturingHandler(bool streaming) : HttpMessageHandler
    {
        public string RequestBody { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestBody = request.Content is null
                ? string.Empty
                : await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            string body = streaming ? StreamingResponse : CompletionResponse;
            StringContent content = new(body, Encoding.UTF8, streaming ? "text/event-stream" : "application/json");

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = content
            };
        }
    }
}
#pragma warning restore SCME0001