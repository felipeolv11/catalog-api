using catalog_api.Controllers;
using catalog_api.DTOs;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;

namespace catalog_api_xunit_tests.UnitTests;

public class GetCategoriasUnitTests : IClassFixture<CatalogoUnitTestFixture>
{
    private readonly CategoriasController _controller;

    public GetCategoriasUnitTests(CatalogoUnitTestFixture controller)
    {
        _controller = new CategoriasController(controller.repository, controller.mapper, controller.cache);
    }

    [Fact]
    public async Task GetCategoriaById_OKResult()
    {
        var catId = 1;

        var data = await _controller.Get(catId);

        data.Result.Should().BeOfType<OkObjectResult>()
            .Which.StatusCode.Should().Be(200);
    }

    [Fact]
    public async Task GetCategoriaById_NotFoundResult()
    {
        var catId = 999;

        var data = await _controller.Get(catId);

        data.Result.Should().BeOfType<NotFoundResult>()
            .Which.StatusCode.Should().Be(404);
    }

    [Fact]
    public async Task GetCategorias_Return_ListOfCategoriaDTO()
    {
        var data = await _controller.Get();

        data.Result.Should().BeOfType<OkObjectResult>()
            .Which.Value.Should().BeAssignableTo<IEnumerable<CategoriaDTO>>()
            .And.NotBeNull();
    }
}
