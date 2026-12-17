using catalog_api.Controllers;
using catalog_api.DTOs;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;

namespace catalog_api_xunit_tests.UnitTests;

public class PutCategoriasUnitTests : IClassFixture<CatalogoUnitTestFixture>
{
    private readonly CategoriasController _controller;

    public PutCategoriasUnitTests(CatalogoUnitTestFixture controller)
    {
        _controller = new CategoriasController(controller.repository, controller.mapper, controller.cache);
    }

    [Fact]
    public async Task PutCategoria_Return_OkResult()
    {
        var catId = 1;

        var updatedCategoriaDto = new CategoriaDTO
        {
            CategoriaId = catId,
            Nome = "Categoria Atualizada - Testes",
            ImagemUrl = "imagem1.jpg"
        };

        var result = await _controller.Put(catId, updatedCategoriaDto);

        result.Should().NotBeNull();
        result.Result.Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public async Task PutCategoria_Return_BadRequest()
    {
        var minhaCategoria = new CategoriaDTO
        {
            CategoriaId = 1,
            Nome = "Categoria Atualizada - Testes",
            ImagemUrl = "imagem1.jpg"
        };

        var data = await _controller.Put(1000, minhaCategoria);

        data.Result.Should().BeOfType<BadRequestResult>().Which.StatusCode.Should().Be(400);
    }
}
