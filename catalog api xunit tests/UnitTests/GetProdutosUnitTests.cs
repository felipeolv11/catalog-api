using catalog_api.Controllers;
using catalog_api.DTOs;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;

namespace catalog_api_xunit_tests.UnitTests;

public class GetProdutoUnitTests : IClassFixture<CatalogoUnitTestFixture>
{
    private readonly ProdutosController _controller;

    public GetProdutoUnitTests(CatalogoUnitTestFixture controller)
    {
        _controller = new ProdutosController(controller.repository, controller.mapper, controller.cache);
    }

    [Fact]
    public async Task GetProdutoById_OKResult()
    {
        var prodId = 2;

        var data = await _controller.Get(prodId);

        data.Result.Should().BeOfType<OkObjectResult>()
            .Which.StatusCode.Should().Be(200);
    }

    [Fact]
    public async Task GetProdutoById_NotFoundResult()
    {
        var prodId = 999;

        var data = await _controller.Get(prodId);

        data.Result.Should().BeOfType<NotFoundResult>()
            .Which.StatusCode.Should().Be(404);
    }

    [Fact]
    public async Task GetProdutos_Return_ListOfProdutoDTO()
    {
        var data = await _controller.Get();

        data.Result.Should().BeOfType<OkObjectResult>()
            .Which.Value.Should().BeAssignableTo <IEnumerable<ProdutoDTO>>()
            .And.NotBeNull();
    }
}
