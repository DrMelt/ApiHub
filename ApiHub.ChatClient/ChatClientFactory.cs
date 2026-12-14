using ApiHub.Contract.Models;
using Microsoft.Extensions.AI;
using OpenAI;
using System.ClientModel;
using System.ClientModel.Primitives;

namespace ApiHub.ChatClient;

/// <summary>ChatClient 的静态工厂。</summary>
public static class ChatClientFactory
{
    /// <summary>由提供商定义与提供商模型名建立直连模型的裸 IChatClient，中间件由调用方自行叠加。</summary>
    public static IChatClient CreateChatClient(this ProviderDefinition provider, ProviderModelName providerModelName)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(providerModelName);

        return CreateChatClient(
            providerModelName,
            provider.BaseAddress,
            provider.ApiKey,
            requestOptions: null,
            transport: null);
    }

    /// <summary>由模型连接信息建立直连模型的裸 IChatClient，中间件由调用方自行叠加。使用提供商模型名发起请求，上下文与模型请求选项已知时随客户端提供。</summary>
    public static IChatClient CreateChatClient(this ModelConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);

        IChatClient client = CreateChatClient(
            connection.ProviderModelName,
            connection.BaseAddress,
            connection.ApiKey,
            connection.RequestOptions,
            transport: null);
        ModelContextLength? contextLength = connection.ContextLength;

        return contextLength is null
            ? client
            : new ContextAwareChatClient(client, contextLength);
    }

    internal static IChatClient CreateChatClient(
        ProviderModelName providerModelName,
        ProviderEndpoint baseAddress,
        ApiKey apiKey,
        ModelRequestOptions? requestOptions,
        PipelineTransport? transport)
    {
        OpenAIClientOptions options = new()
        {
            Endpoint = baseAddress.Address
        };
        if (requestOptions is not null)
        {
            options.AddPolicy(new RequestOptionsPolicy(requestOptions), PipelinePosition.PerCall);
        }

        if (transport is not null)
        {
            options.Transport = transport;
        }

        OpenAIClient client = new(new ApiKeyCredential(apiKey.Value), options);

        return client.GetChatClient(providerModelName.Value).AsIChatClient();
    }
}
