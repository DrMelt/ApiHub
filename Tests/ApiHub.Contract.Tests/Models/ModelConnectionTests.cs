using ApiHub.Contract.Models;
using ApiHub.Tests.Fixture;

namespace ApiHub.Contract.Tests.Models;

public class ModelConnectionTests
{
    [Fact]
    public void 请求选项从模型定义复制()
    {
        ModelDefinition model = TestData.Model(
            "qwen-plus",
            requestOptions: """{ "enable_search": true }""");

        ModelConnection connection = ModelConnection.Create(model, TestData.Provider("dashscope"));

        Assert.Equal(model.RequestOptions, connection.RequestOptions);
    }

    [Fact]
    public void 请求选项缺省时为null()
    {
        ModelDefinition model = TestData.Model("qwen-plus");

        ModelConnection connection = ModelConnection.Create(model, TestData.Provider("dashscope"));

        Assert.Null(connection.RequestOptions);
    }
}