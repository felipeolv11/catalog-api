using catalog_api.Controllers;
using catalog_api.DTOs;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;

namespace catalog_api_xunit_tests.UnitTests;

public class PostProdutosUnitTests : IClassFixture<CatalogoUnitTestFixture>
{
    private readonly ProdutosController _controller;

    public PostProdutosUnitTests(CatalogoUnitTestFixture controller)
    {
        _controller = new ProdutosController(controller.repository, controller.mapper, controller.cache);
    }

    [Fact]
    public async Task PostProduto_Return_CreatedStatusCode()
    {
        var novoProdutoDto = new ProdutoDTO
        {
            Nome = "Novo Produto",
            Descricao = "Descrição do Novo Produto",
            Preco = 10.99m,
            ImagemUrl = "imagemfake1.jpg",
            CategoriaId = 2
        };

        var data = await _controller.Post(novoProdutoDto);

        var createdResult = data.Result.Should().BeOfType<CreatedAtRouteResult>();
        createdResult.Subject.StatusCode.Should().Be(201);
    }

    [Fact]
    public async Task PostProduto_Return_BadRequest()
    {
        ProdutoDTO prod = null;

        var data = await _controller.Post(prod);

        var badRequestResult = data.Result.Should().BeOfType<BadRequestResult>();
        badRequestResult.Subject.StatusCode.Should().Be(400);
    }
}
