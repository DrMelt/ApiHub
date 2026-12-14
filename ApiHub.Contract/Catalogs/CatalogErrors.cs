using ApiHub.Contract.Models;
using ErrorOr;

namespace ApiHub.Contract.Catalogs;

/// <summary>目录契约的错误。错误码属于契约，供调用方按 Code 判定。</summary>
public static class CatalogErrors
{
    /// <summary>提供商名重复的冲突错误。</summary>
    public static Error DuplicateProvider(ProviderName providerName)
    {
        ArgumentNullException.ThrowIfNull(providerName);

        return Error.Conflict("Catalog.ProviderAlreadyExists", $"提供商 {providerName.Value} 已存在。");
    }

    /// <summary>本地模型名重复的冲突错误。</summary>
    public static Error DuplicateModel(ModelName modelName)
    {
        ArgumentNullException.ThrowIfNull(modelName);

        return Error.Conflict("Catalog.ModelAlreadyExists",
            $"本地模型名 {modelName.Value} 已存在。同一提供商模型可以注册到多个提供商下，改用不同的本地模型名。");
    }

    /// <summary>提供商不在目录中的未找到错误。</summary>
    public static Error ProviderNotFound(ProviderName providerName)
    {
        ArgumentNullException.ThrowIfNull(providerName);

        return Error.NotFound("Catalog.ProviderNotFound", $"提供商 {providerName.Value} 不存在。");
    }

    /// <summary>模型不在目录中的未找到错误。</summary>
    public static Error ModelNotFound(ModelName modelName)
    {
        ArgumentNullException.ThrowIfNull(modelName);

        return Error.NotFound("Catalog.ModelNotFound", $"模型 {modelName.Value} 不存在。");
    }
}
