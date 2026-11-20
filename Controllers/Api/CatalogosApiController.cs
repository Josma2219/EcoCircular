using System.Security.Claims;
using EcoCircular.Web.Models.Backend;
using EcoCircular.Web.Services.Backend;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcoCircular.Web.Controllers.Api;

[ApiController]
[Route("api/catalogos")]
public sealed class CatalogosApiController : ControllerBase
{
    private readonly CatalogoService _catalogos;
    private readonly AuditoriaService _auditoria;
    public CatalogosApiController(CatalogoService catalogos,AuditoriaService auditoria)
    {
        _catalogos=catalogos;_auditoria=auditoria;
    }
    private int UsuarioId=>int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private async Task<IActionResult> AuditResult(OperacionResultado r,string tabla,string accion,string? id)
    {
        if(!r.Exito) return BadRequest(new {mensaje=r.Mensaje});
        await _auditoria.RegistrarAsync(UsuarioId,tabla,id??r.Id?.ToString(),accion,r.Mensaje);
        return Ok(r);
    }

    [HttpGet("categorias")]
    public Task<List<CategoriaDto>> Categorias(CancellationToken ct) => _catalogos.CategoriasAsync(ct:ct);
    [HttpGet("materiales")]
    public Task<List<MaterialDto>> Materiales(CancellationToken ct) => _catalogos.MaterialesAsync(ct:ct);
    [HttpGet("unidades")]
    public Task<List<UnidadDto>> Unidades(CancellationToken ct) => _catalogos.UnidadesAsync(ct);

    [Authorize(Roles="Administrador")]
    [HttpGet("categorias/todas")]
    public Task<List<CategoriaDto>> TodasCategorias(CancellationToken ct) => _catalogos.CategoriasAsync(true,ct);
    [Authorize(Roles="Administrador")]
    [HttpGet("materiales/todos")]
    public Task<List<MaterialDto>> TodosMateriales(CancellationToken ct) => _catalogos.MaterialesAsync(true,ct);

    [Authorize(Roles="Administrador"),HttpPost("categorias"),ValidateAntiForgeryToken]
    public async Task<IActionResult> CrearCategoria([FromBody] CategoriaRequest r,CancellationToken ct) =>
        await AuditResult(await _catalogos.GuardarCategoriaAsync(null,r,ct),"CategoriasMaterial","Crear",null);
    [Authorize(Roles="Administrador"),HttpPut("categorias/{id:int}"),ValidateAntiForgeryToken]
    public async Task<IActionResult> EditarCategoria(int id,[FromBody] CategoriaRequest r,CancellationToken ct) =>
        await AuditResult(await _catalogos.GuardarCategoriaAsync(id,r,ct),"CategoriasMaterial","Editar",id.ToString());
    [Authorize(Roles="Administrador"),HttpPatch("categorias/{id:int}/estado"),ValidateAntiForgeryToken]
    public async Task<IActionResult> EstadoCategoria(int id,[FromBody] CambioEstadoRequest r,CancellationToken ct)
    {
        if(!await _catalogos.EstadoCategoriaAsync(id,r.Activo,ct)) return NotFound();
        await _auditoria.RegistrarAsync(UsuarioId,"CategoriasMaterial",id.ToString(),"Editar","Cambio de estado");
        return Ok(new {mensaje="Estado actualizado."});
    }

    [Authorize(Roles="Administrador"),HttpPost("materiales"),ValidateAntiForgeryToken]
    public async Task<IActionResult> CrearMaterial([FromBody] MaterialRequest r,CancellationToken ct) =>
        await AuditResult(await _catalogos.GuardarMaterialAsync(null,r,ct),"Materiales","Crear",null);
    [Authorize(Roles="Administrador"),HttpPut("materiales/{id:int}"),ValidateAntiForgeryToken]
    public async Task<IActionResult> EditarMaterial(int id,[FromBody] MaterialRequest r,CancellationToken ct) =>
        await AuditResult(await _catalogos.GuardarMaterialAsync(id,r,ct),"Materiales","Editar",id.ToString());
    [Authorize(Roles="Administrador"),HttpPatch("materiales/{id:int}/estado"),ValidateAntiForgeryToken]
    public async Task<IActionResult> EstadoMaterial(int id,[FromBody] CambioEstadoRequest r,CancellationToken ct)
    {
        if(!await _catalogos.EstadoMaterialAsync(id,r.Activo,ct)) return NotFound();
        await _auditoria.RegistrarAsync(UsuarioId,"Materiales",id.ToString(),"Editar","Cambio de estado");
        return Ok(new {mensaje="Estado actualizado."});
    }

    [Authorize(Roles="Administrador"),HttpPost("unidades"),ValidateAntiForgeryToken]
    public async Task<IActionResult> CrearUnidad([FromBody] UnidadRequest r,CancellationToken ct) =>
        await AuditResult(await _catalogos.GuardarUnidadAsync(null,r,ct),"UnidadesMedida","Crear",null);
    [Authorize(Roles="Administrador"),HttpPut("unidades/{id:int}"),ValidateAntiForgeryToken]
    public async Task<IActionResult> EditarUnidad(int id,[FromBody] UnidadRequest r,CancellationToken ct)
    {
        if(id<1 || id>255) return BadRequest(new {mensaje="Id de unidad inválido."});
        return await AuditResult(await _catalogos.GuardarUnidadAsync((byte)id,r,ct),"UnidadesMedida","Editar",id.ToString());
    }
}
public sealed record CambioEstadoRequest(bool Activo);
