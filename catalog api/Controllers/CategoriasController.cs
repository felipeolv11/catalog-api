using Asp.Versioning;
using AutoMapper;
using catalog_api.Context;
using catalog_api.DTOs;
using catalog_api.DTOs.Mappings;
using catalog_api.Models;
using catalog_api.Pagination;
using catalog_api.Repositories.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;

namespace catalog_api.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
[ApiVersion("1.0")]
[Produces("application/json")]
[EnableCors("OrigensComAcessoPermitido")]
public class CategoriasController : ControllerBase
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;

    public CategoriasController(IUnitOfWork uow, IMapper mapper)
    {
        _uow = uow;
        _mapper = mapper;
    }

    [HttpGet("Paginação")]
    [Authorize(Policy = "UserOnly")]
    [EndpointSummary("Obtém as categorias com paginação")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<CategoriaDTO>>> Get([FromQuery] CategoriasParameters categoriasParameters)
    {
        var categorias = await _uow.CategoriaRepository.GetCategoriasAsync(categoriasParameters);

        var metadata = new
        {
            categorias.Count,
            categorias.PageSize,
            categorias.PageCount,
            categorias.TotalItemCount,
            categorias.HasNextPage,
            categorias.HasPreviousPage
        };

        Response.Headers.Append("X-Pagination", JsonConvert.SerializeObject(metadata));

        var categoriasDto = _mapper.Map<IEnumerable<CategoriaDTO>>(categorias);

        return Ok(categoriasDto);
    }

    [HttpGet("Filtro/Nome/Paginação")]
    [Authorize(Policy = "UserOnly")]
    [EndpointSummary("Obtém as categorias filtradas pelo nome, com paginação")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<CategoriaDTO>>> GetCategoriasFiltradas([FromQuery] CategoriasFiltroNome categoriasFilterParameters)
    {
        var categorias = await _uow.CategoriaRepository.GetCategoriasFiltroNomeAsync(categoriasFilterParameters);

        var metadata = new
        {
            categorias.Count,
            categorias.PageSize,
            categorias.PageCount,
            categorias.TotalItemCount,
            categorias.HasNextPage,
            categorias.HasPreviousPage
        };

        Response.Headers.Append("X-Pagination", JsonConvert.SerializeObject(metadata));

        var categoriasDto = _mapper.Map<IEnumerable<CategoriaDTO>>(categorias);

        return Ok(categoriasDto);
    }

    [HttpGet]
    [Authorize(Policy = "UserOnly")]
    [EndpointSummary("Obtém todas as categorias")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<CategoriaDTO>>> Get()
    {
        var categorias = await _uow.CategoriaRepository.GetAllAsync();

        if (categorias is null)
            return NotFound();

        var categoriasDto = _mapper.Map<IEnumerable<CategoriaDTO>>(categorias);

        return Ok(categoriasDto);
    }

    [HttpGet("{id:int}", Name = "ObterCategoria")]
    [Authorize(Policy = "UserOnly")]
    [EndpointSummary("Obtém uma categoria pelo id")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CategoriaDTO>> Get(int id)
    {
        var categoria = await _uow.CategoriaRepository.GetAsync(c => c.CategoriaId == id);

        if (categoria is null)
            return NotFound();

        var categoriaDto = _mapper.Map<CategoriaDTO>(categoria);

        return Ok(categoriaDto);
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    [EndpointSummary("Inclui uma nova categoria")]
    [EndpointDescription("""
        Exemplo de request:

        ```
        POST api/v1/categorias
        {
            "nome": "categoria1",
            "imagemUrl": "http://teste.net/1.jpg"
        }
        ```
        """)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CategoriaDTO>> Post(CategoriaDTO categoriaDto)
    {
        if (categoriaDto is null)
            return BadRequest();

        var categoria = _mapper.Map<Categoria>(categoriaDto);

        var novaCategoria = _uow.CategoriaRepository.Create(categoria);
        await _uow.CommitAsync();

        var novaCategoriaDto = _mapper.Map<CategoriaDTO>(novaCategoria);

        return new CreatedAtRouteResult("ObterCategoria",
            new { id = novaCategoriaDto.CategoriaId }, novaCategoriaDto);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "AdminOnly")]
    [EndpointSummary("Atualiza uma categoria")]
    [EndpointDescription("""
        Exemplo de request:

        ```
        PUT api/v1/categorias/1
        {
            "categoriaId": 1,
            "nome": "categoria atualizada",
            "imagemUrl": "http://teste.net/1.jpg"
        }
        ```
        """)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CategoriaDTO>> Put(int id, CategoriaDTO categoriaDto)
    {
        if (id != categoriaDto.CategoriaId)
            return BadRequest();

        var categoria = _mapper.Map<Categoria>(categoriaDto);

        var categoriaAtualizada = _uow.CategoriaRepository.Update(categoria);
        await _uow.CommitAsync();

        var categoriaAtualizadaDto = _mapper.Map<CategoriaDTO>(categoriaAtualizada);

        return Ok(categoriaAtualizadaDto);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "SuperAdminOnly")]
    [EndpointSummary("Exclui uma categoria")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CategoriaDTO>> Delete(int id)
    {
        var categoria = await _uow.CategoriaRepository.GetAsync(c => c.CategoriaId == id);

        if (categoria is null)
            return NotFound();

        var categoriaExcluida = _uow.CategoriaRepository.Delete(categoria);
        await _uow.CommitAsync();

        var categoriaExcluidaDto = _mapper.Map<CategoriaDTO>(categoriaExcluida);

        return Ok(categoriaExcluidaDto);
    }
}
