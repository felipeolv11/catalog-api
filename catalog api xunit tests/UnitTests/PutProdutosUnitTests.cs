using catalog_api.Controllers;
using catalog_api.DTOs;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;

namespace catalog_api_xunit_tests.UnitTests;

public class PutProdutosUnitTests : IClassFixture<CatalogoUnitTestFixture>
{
    private readonly ProdutosController _controller;

    public PutProdutosUnitTests(CatalogoUnitTestFixture controller)
    {
        _controller = new ProdutosController(controller.repository, controller.mapper, controller.cache);
    }

    [Fact]
    public async Task PutProduto_Return_OkResult()
    {
        var prodId = 1;

        var updatedProdutoDto = new ProdutoDTO
        {
            ProdutoId = prodId,
            Nome = "Produto Atualizado - Testes",
            Descricao = "Minha Descricao",
            Preco = 10.99m,
            ImagemUrl = "imagem1.jpg",
            CategoriaId = 1
        };

        var result = await _controller.Put(prodId, updatedProdutoDto);

        result.Should().NotBeNull();
        result.Result.Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public async Task PutProduto_Return_BadRequest()
    {
        var meuProduto = new ProdutoDTO
        {
            ProdutoId = 1,
            Nome = "Produto Atualizado - Testes",
            Descricao = "Minha Descricao alterada",
            ImagemUrl = "imagem1.jpg",
            CategoriaId = 2
        };

        var data = await _controller.Put(1000, meuProduto);

        data.Result.Should().BeOfType<BadRequestResult>().Which.StatusCode.Should().Be(400);
    }
}
