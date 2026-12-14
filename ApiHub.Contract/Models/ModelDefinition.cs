namespace ApiHub.Contract.Models;

/// <summary>模型定义：本地模型名、提供商归属、请求提供商时使用的模型名、可选的上下文窗口长度与请求选项。</summary>
public sealed record ModelDefinition
{
    /// <summary>目录内的本地模型名，用作选择与流程引用，在目录内唯一。</summary>
    public required ModelName ModelName
    {
        get; init;
    }

    /// <summary>提供该模型的提供商名。</summary>
    public required ProviderName ProviderName
    {
        get; init;
    }

    /// <summary>请求提供商时使用的模型名。</summary>
    public required ProviderModelName ProviderModelName
    {
        get; init;
    }

    /// <summary>模型上下文窗口长度，null 表示未知。</summary>
    public required ModelContextLength? ContextLength
    {
        get; init;
    }

    /// <summary>合并到请求体的附加选项，null 表示没有。</summary>
    public ModelRequestOptions? RequestOptions
    {
        get; init;
    }

    /// <summary>由字段构成定义。上下文长度与请求选项可缺省。字段自身的合法性由各类型对象的解析口保证。</summary>
    public static ModelDefinition Create(
            ModelName modelName,
            ProviderName providerName,
            ProviderModelName providerModelName,
            ModelContextLength? contextLength = null,
            ModelRequestOptions? requestOptions = null) =>
            new()
            {
                ModelName = modelName,
                ProviderName = providerName,
                ProviderModelName = providerModelName,
                ContextLength = contextLength,
                RequestOptions = requestOptions
            };
}
