using ApiHub.Contract.Models;
using ApiHub.Tests.Fixture;
using ErrorOr;

namespace ApiHub.Contract.Tests.Models;

public class ModelRequestOptionsTests
{
    [Fact]
    public void 合法对象被接受并规范化()
    {
        ModelRequestOptions options = TestData.RequestOptions("""
            {
              "enable_search": true,
              "search_options": { "forced_search": true }
            }
            """);

        Assert.Equal("""{"enable_search":true,"search_options":{"forced_search":true}}""", options.Json);
    }

    [Fact]
    public void 属性顺序保留()
    {
        ModelRequestOptions options = TestData.RequestOptions("""{ "b": 1, "a": 2 }""");

        Assert.Equal("""{"b":1,"a":2}""", options.Json);
    }

    [Fact]
    public void 空白差异规范化后相等()
    {
        ModelRequestOptions first = TestData.RequestOptions("""{ "a": 1 }""");
        ModelRequestOptions second = TestData.RequestOptions("""{"a":1}""");

        Assert.Equal(first, second);
    }

    [Fact]
    public void 空文本被拒()
    {
        ErrorOr<ModelRequestOptions> result = ModelRequestOptions.Create(" ");

        Assert.True(result.IsError);
        Assert.Equal("ModelRequestOptions.Invalid", result.FirstError.Code);
    }

    [Fact]
    public void 非法JSON被拒()
    {
        ErrorOr<ModelRequestOptions> result = ModelRequestOptions.Create("{ \"a\": ");

        Assert.True(result.IsError);
        Assert.Equal("ModelRequestOptions.Invalid", result.FirstError.Code);
    }

    [Fact]
    public void 非对象根节点被拒()
    {
        ErrorOr<ModelRequestOptions> array = ModelRequestOptions.Create("[]");
        ErrorOr<ModelRequestOptions> scalar = ModelRequestOptions.Create("1");

        Assert.True(array.IsError);
        Assert.True(scalar.IsError);
        Assert.Equal("ModelRequestOptions.Invalid", array.FirstError.Code);
        Assert.Equal("ModelRequestOptions.Invalid", scalar.FirstError.Code);
    }

    [Fact]
    public void 保留键被拒()
    {
        foreach (string name in new[] { "model", "messages", "stream", "stream_options" })
        {
            ErrorOr<ModelRequestOptions> result = ModelRequestOptions.Create($$"""{ "{{name}}": "x" }""");

            Assert.True(result.IsError);
            Assert.Equal("ModelRequestOptions.Invalid", result.FirstError.Code);
        }
    }

    [Fact]
    public void 顶层重复键被拒()
    {
        ErrorOr<ModelRequestOptions> result = ModelRequestOptions.Create("""{ "enable_search": true, "Enable_Search": false }""");

        Assert.True(result.IsError);
        Assert.Equal("ModelRequestOptions.Invalid", result.FirstError.Code);
    }

    [Fact]
    public void 嵌套重复键被拒()
    {
        ErrorOr<ModelRequestOptions> result = ModelRequestOptions.Create("""{ "search": { "type": "a", "Type": "b" } }""");

        Assert.True(result.IsError);
        Assert.Equal("ModelRequestOptions.Invalid", result.FirstError.Code);
    }

    [Fact]
    public void 工具结构非法被拒()
    {
        ErrorOr<ModelRequestOptions> notArray = ModelRequestOptions.Create("""{ "tools": 1 }""");
        ErrorOr<ModelRequestOptions> missingType = ModelRequestOptions.Create("""{ "tools": [{ "name": "search" }] }""");
        ErrorOr<ModelRequestOptions> emptyType = ModelRequestOptions.Create("""{ "tools": [{ "type": " " }] }""");

        Assert.True(notArray.IsError);
        Assert.True(missingType.IsError);
        Assert.True(emptyType.IsError);
        Assert.Equal("ModelRequestOptions.Invalid", notArray.FirstError.Code);
        Assert.Equal("ModelRequestOptions.Invalid", missingType.FirstError.Code);
        Assert.Equal("ModelRequestOptions.Invalid", emptyType.FirstError.Code);
    }
}