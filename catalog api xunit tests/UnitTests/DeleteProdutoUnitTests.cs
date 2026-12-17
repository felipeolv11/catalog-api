using catalog_api.Controllers;
using catalog_api.DTOs;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;

namespace catalog_api_xunit_tests.UnitTests;

public class DeleteProdutoUnitTests : IClassFixture<CatalogoUnitTestFixture>
{
    private readonly ProdutosController _controller;

    public DeleteProdutoUnitTests(CatalogoUnitTestFixture controller)
    {
        _controller = new ProdutosController(controller.repository, controller.mapper, controller.cache);
    }

    [Fact]
    public async Task DeleteProdutoById_Return_OkResult()
    {
        var prodId = 1;

        var result = await _controller.Delete(prodId);

        result.Should().NotBeNull();
        result.Result.Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public async Task DeleteProdutoById_Return_NotFound()
    {
        var prodId = 999;

        var result = await _controller.Delete(prodId) as ActionResult<ProdutoDTO>;

        result.Should().NotBeNull();
        result.Result.Should().BeOfType<NotFoundResult>();
    }
}
