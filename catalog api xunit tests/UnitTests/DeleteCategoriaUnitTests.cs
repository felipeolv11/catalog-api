using catalog_api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;

namespace catalog_api_xunit_tests.UnitTests;

public class DeleteCategoriaUnitTests : IClassFixture<CatalogoUnitTestFixture>
{
    private readonly CategoriasController _controller;

    public DeleteCategoriaUnitTests(CatalogoUnitTestFixture controller)
    {
        _controller = new CategoriasController(controller.repository, controller.mapper, controller.cache);
    }

    [Fact]
    public async Task DeleteCategoriaById_Return_OkResult()
    {
        var catId = 1;

        var result = await _controller.Delete(catId);

        result.Should().NotBeNull();
        result.Result.Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public async Task DeleteCategoriaById_Return_NotFound()
    {
        var catId = 999;

        var result = await _controller.Delete(catId);

        result.Should().NotBeNull();
        result.Result.Should().BeOfType<NotFoundResult>();
    }
}
