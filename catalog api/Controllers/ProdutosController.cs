using Asp.Versioning;
using AutoMapper;
using catalog_api.Context;
using catalog_api.DTOs;
using catalog_api.Models;
using catalog_api.Pagination;
using catalog_api.Repositories.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.JsonPatch;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Newtonsoft.Json;

namespace catalog_api.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
[ApiVersion("1.0")]
[Produces("application/json")]
[EnableCors("OrigensComAcessoPermitido")]
public class ProdutosController : ControllerBase
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;
    private readonly IMemoryCache _cache;
    private const string CacheProdutosKey = "CacheProdutos";

    public ProdutosController(IUnitOfWork uow, IMapper mapper, IMemoryCache cache)
    {
        _uow = uow;
        _mapper = mapper;
        _cache = cache;
    }

    [HttpGet("Categoria/{id}")]
    [Authorize(Policy = "UserOnly")]
    [EndpointSummary("Obtém os produtos de uma categoria")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<ProdutoDTO>>> GetProdutosPorCategoria(int id)
    {
        var produtos = await _uow.ProdutoRepository.GetProdutosPorCategoriaAsync(id);

        if (produtos is null)
            return NotFound();

        var produtosDto = _mapper.Map<IEnumerable<ProdutoDTO>>(produtos);

        return Ok(produtosDto);
    }

    [HttpGet("Paginação")]
    [Authorize(Policy = "UserOnly")]
    [EndpointSummary("Obtém os produtos com paginação")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<ProdutoDTO>>> Get([FromQuery] ProdutosParameters produtosParameters)
    {
        var produtos = await _uow.ProdutoRepository.GetProdutosAsync(produtosParameters);

        var metadata = new
        {
            produtos.Count,
            produtos.PageSize,
            produtos.PageCount,
            produtos.TotalItemCount,
            produtos.HasNextPage,
            produtos.HasPreviousPage
        };

        Response.Headers.Append("X-Pagination", JsonConvert.SerializeObject(metadata));

        var produtosDto = _mapper.Map<IEnumerable<ProdutoDTO>>(produtos);

        return Ok(produtosDto);
    }

    [HttpGet("Filtro/Preço/Paginação")]
    [Authorize(Policy = "UserOnly")]
    [EndpointSummary("Obtém os produtos filtrados pelo preço, com paginação")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<ProdutoDTO>>> GetProdutosFilterPreco([FromQuery] ProdutosFiltroPreco produtosFilterParameters)
    {
        var produtos = await _uow.ProdutoRepository.GetProdutosFiltroPrecoAsync(produtosFilterParameters);

        var metadata = new
        {
            produtos.Count,
            produtos.PageSize,
            produtos.PageCount,
            produtos.TotalItemCount,
            produtos.HasNextPage,
            produtos.HasPreviousPage
        };

        Response.Headers.Append("X-Pagination", JsonConvert.SerializeObject(metadata));

        var produtosDto = _mapper.Map<IEnumerable<ProdutoDTO>>(produtos);

        return Ok(produtosDto);
    }

    [HttpGet]
    [Authorize(Policy = "UserOnly")]
    [EndpointSummary("Obtém todos os produtos")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<ProdutoDTO>>> Get()
    {
        if (!_cache.TryGetValue(CacheProdutosKey, out IEnumerable<ProdutoDTO>? produtosDto))
        {
            var produtos = await _uow.ProdutoRepository.GetAllAsync();

            if (produtos is null || !produtos.Any())
                return NotFound();

            produtosDto = _mapper.Map<IEnumerable<ProdutoDTO>>(produtos);

            SetCache(CacheProdutosKey, produtosDto);
        }

        return Ok(produtosDto);
    }

    [HttpGet("{id:int}", Name = "ObterProduto")]
    [Authorize(Policy = "UserOnly")]
    [EndpointSummary("Obtém um produto pelo id")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProdutoDTO>> Get(int id)
    {
        var cacheProdutoKey = GetCacheProdutoKey(id);

        if (!_cache.TryGetValue(cacheProdutoKey, out ProdutoDTO? produtoDto))
        {
            var produto = await _uow.ProdutoRepository.GetAsync(p => p.ProdutoId == id);

            if (produto is null)
                return NotFound();

            produtoDto = _mapper.Map<ProdutoDTO>(produto);

            SetCache(cacheProdutoKey, produtoDto);
        }

        return Ok(produtoDto);
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    [EndpointSummary("Inclui um novo produto")]
    [EndpointDescription("""
        Exemplo de request:

        ```
        POST api/v1/produtos
        {
            "nome": "produto1",
            "descricao": "descrição do produto1",
            "preco": 9.99,
            "imagemUrl": "http://teste.net/produto1.jpg",
            "categoriaId": 1
        }
        ```
        """)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProdutoDTO>> Post(ProdutoDTO produtoDto)
    {
        if (produtoDto is null)
            return BadRequest();

        var produto = _mapper.Map<Produto>(produtoDto);

        var novoProduto = _uow.ProdutoRepository.Create(produto);
        await _uow.CommitAsync();

        var novoProdutoDto = _mapper.Map<ProdutoDTO>(novoProduto);

        InvalidateCacheAfterChange(novoProdutoDto.ProdutoId, novoProdutoDto);

        return new CreatedAtRouteResult("ObterProduto",
            new { id = novoProdutoDto.ProdutoId }, novoProdutoDto);
    }

    [HttpPatch("{id}")]
    [Authorize(Policy = "AdminOnly")]
    [EndpointSummary("Atualiza parcialmente um produto")]
    [EndpointDescription("""
        Exemplo de request:

        ```
        PATCH api/v1/produtos/1
        [
            {
                "op": "replace",
                "path": "/estoque",
                "value": 10
            },
            {
                "op": "replace",
                "path": "/dataCadastro",
                "value": "2030-01-01T00:00:00"
            }
        ]
        ```
        """)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProdutoDTOUpdateResponse>> Patch(int id, JsonPatchDocument<ProdutoDTOUpdateRequest> patchProdutoDto)
    {
        if (patchProdutoDto is null || id <= 0)
            return BadRequest();

        var produto = await _uow.ProdutoRepository.GetAsync(p => p.ProdutoId == id);

        if (produto is null)
            return NotFound();

        var produtoUpdateRequest = _mapper.Map<ProdutoDTOUpdateRequest>(produto);

        patchProdutoDto.ApplyTo(produtoUpdateRequest, ModelState);

        if (!ModelState.IsValid || !TryValidateModel(produtoUpdateRequest))
            return BadRequest(ModelState);

        _mapper.Map(produtoUpdateRequest, produto);

        _uow.ProdutoRepository.Update(produto);
        await _uow.CommitAsync();

        InvalidateCacheAfterChange(id, _mapper.Map<ProdutoDTO>(produto));

        return Ok(_mapper.Map<ProdutoDTOUpdateResponse>(produto));
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "AdminOnly")]
    [EndpointSummary("Atualiza um produto")]
    [EndpointDescription("""
        Exemplo de request:

        ```
        PUT api/v1/produtos/1
        {
            "produtoId": 1,
            "nome": "produto atualizado",
            "descricao": "descrição atualizada",
            "preco": 19.99,
            "imagemUrl": "http://teste.net/produto1.jpg",
            "categoriaId": 1
        }
        ```
        """)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProdutoDTO>> Put(int id, ProdutoDTO produtoDto)
    {
        if (id <= 0 || produtoDto is null || id != produtoDto?.ProdutoId)
            return BadRequest();

        var produto = _mapper.Map<Produto>(produtoDto);

        var produtoAtualizado = _uow.ProdutoRepository.Update(produto);
        await _uow.CommitAsync();

        var produtoAtualizadoDto = _mapper.Map<ProdutoDTO>(produtoAtualizado);

        InvalidateCacheAfterChange(id, produtoAtualizadoDto);

        return Ok(produtoAtualizadoDto);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "AdminOnly")]
    [EndpointSummary("Exclui um produto")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProdutoDTO>> Delete(int id)
    {
        var produto = await _uow.ProdutoRepository.GetAsync(p => p.ProdutoId == id);

        if (produto is null)
            return NotFound();

        var produtoExcluido = _uow.ProdutoRepository.Delete(produto);
        await _uow.CommitAsync();

        var produtoExcluidoDto = _mapper.Map<ProdutoDTO>(produtoExcluido);

        InvalidateCacheAfterChange(id);

        return Ok(produtoExcluidoDto);
    }

    private static string GetCacheProdutoKey(int id) => $"CacheProduto_{id}";

    private void SetCache<T>(string key, T data)
    {
        var cacheOptions = new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30),
            SlidingExpiration = TimeSpan.FromSeconds(15),
            Priority = CacheItemPriority.High
        };

        _cache.Set(key, data, cacheOptions);
    }

    private void InvalidateCacheAfterChange(int id, ProdutoDTO? produtoDto = null)
    {
        _cache.Remove(CacheProdutosKey);
        _cache.Remove(GetCacheProdutoKey(id));

        if (produtoDto is not null)
            SetCache(GetCacheProdutoKey(id), produtoDto);
    }
}
