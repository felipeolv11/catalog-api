using catalog_api.Controllers;
using catalog_api.DTOs;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;

namespace catalog_api_xunit_tests.UnitTests;

public class PostCategoriasUnitTests : IClassFixture<CatalogoUnitTestFixture>
{
    private readonly CategoriasController _controller;

    public PostCategoriasUnitTests(CatalogoUnitTestFixture controller)
    {
        _controller = new CategoriasController(controller.repository, controller.mapper, controller.cache);
    }

    [Fact]
    public async Task PostCategoria_Return_CreatedStatusCode()
    {
        var novaCategoriaDto = new CategoriaDTO
        {
            Nome = "Nova Categoria",
            ImagemUrl = "imagemfake1.jpg"
        };

        var data = await _controller.Post(novaCategoriaDto);

        var createdResult = data.Result.Should().BeOfType<CreatedAtRouteResult>();
        createdResult.Subject.StatusCode.Should().Be(201);
    }

    [Fact]
    public async Task PostCategoria_Return_BadRequest()
    {
        CategoriaDTO cat = null;

        var data = await _controller.Post(cat);

        var badRequestResult = data.Result.Should().BeOfType<BadRequestResult>();
        badRequestResult.Subject.StatusCode.Should().Be(400);
    }
}
