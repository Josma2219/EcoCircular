using System.Security.Claims;
using EcoCircular.Web.Models.Backend;
using EcoCircular.Web.Services.Backend;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcoCircular.Web.Controllers.Api;

[ApiController]
[Route("api/intercambios")]
public sealed class IntercambiosApiController : ControllerBase
{
    private readonly PublicacionService _publicaciones;
    private readonly IntercambioService _intercambios;
    private readonly AuditoriaService _auditoria;
    private readonly ILogger<IntercambiosApiController> _logger;
    public IntercambiosApiController(PublicacionService publicaciones,IntercambioService intercambios,AuditoriaService auditoria, ILogger<IntercambiosApiController> logger)
    { _publicaciones=publicaciones;_intercambios=intercambios;_auditoria=auditoria;_logger=logger; }
    private int UsuarioId=>int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("publicaciones")]
    public Task<PaginaDto<PublicacionDto>> Catalogo([FromQuery] int pagina=1,[FromQuery] int tamano=12,
        [FromQuery] string? buscar=null,[FromQuery] int? categoria=null,[FromQuery] int? material=null,
        [FromQuery] string? provincia=null,[FromQuery] string? canton=null,
        [FromQuery] string? operacion=null,CancellationToken ct=default) =>
        _publicaciones.BuscarAsync(pagina,tamano,buscar,categoria,material,provincia,canton,operacion,ct);

    [HttpGet("publicaciones/{id:int}")]
    public async Task<IActionResult> Detalle(int id,CancellationToken ct)
    {
        int? usuario=User.Identity?.IsAuthenticated==true ? UsuarioId : null;
        var p=await _publicaciones.DetalleAsync(id,usuario,User.IsInRole("Administrador"),ct);
        return p is null?NotFound():Ok(p);
    }
    [Authorize(Roles="Ciudadano,Cooperativa,Administrador")]
    [HttpGet("mis-publicaciones")]
    public Task<List<PublicacionDto>> MisPublicaciones(CancellationToken ct)=>_publicaciones.MisPublicacionesAsync(UsuarioId,ct);

    [Authorize(Roles="Ciudadano"),HttpPost("publicaciones"),ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear([FromBody] PublicacionGuardarRequest r,CancellationToken ct)
    {
        try { return await Responder(await _publicaciones.CrearAsync(UsuarioId,r,ct),"Publicaciones","Crear"); }
        catch(Exception ex) {
            _logger.LogError(ex,"Error creando publicacion para usuario {UsuarioId}. Trace={Trace}",UsuarioId,HttpContext.TraceIdentifier);
            return StatusCode(500,new {mensaje="No se pudo crear la publicación. Revisá el registro del servidor.",referencia=HttpContext.TraceIdentifier});
        }
    }
    [Authorize(Roles="Ciudadano"),HttpPut("publicaciones/{id:int}"),ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(int id,[FromBody] PublicacionGuardarRequest r,CancellationToken ct)=>
        await Responder(await _publicaciones.EditarAsync(id,UsuarioId,r,ct),"Publicaciones","Editar");
    [Authorize(Roles="Ciudadano"),HttpPatch("publicaciones/{id:int}/cancelar"),ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancelar(int id,CancellationToken ct)=>
        await Responder(await _publicaciones.CancelarAsync(id,UsuarioId,ct),"Publicaciones","Cancelar");

    [Authorize(Roles="Ciudadano,Cooperativa"),HttpPost("ofertas"),ValidateAntiForgeryToken]
    public async Task<IActionResult> Ofertar([FromBody] OfertaCrearRequest r,CancellationToken ct)
    {
        try { return await Responder(await _intercambios.OfertarAsync(UsuarioId,r,ct),"Ofertas","Crear"); }
        catch(Exception ex){
            _logger.LogError(ex,"Error creando oferta. Usuario={UsuarioId} Trace={Trace}",UsuarioId,HttpContext.TraceIdentifier);
            return StatusCode(500,new {mensaje="No se pudo guardar la oferta. Revisá el registro del servidor.",referencia=HttpContext.TraceIdentifier});
        }
    }
    [Authorize(Roles="Ciudadano,Cooperativa"),HttpGet("mis-ofertas")]
    public Task<List<OfertaDto>> MisOfertas(CancellationToken ct)=>_intercambios.MisOfertasAsync(UsuarioId,ct);
    [Authorize(Roles="Ciudadano,Cooperativa"),HttpGet("ofertas/{id:int}")]
    public async Task<IActionResult> DetalleOferta(int id,CancellationToken ct)
    {
        var oferta=(await _intercambios.MisOfertasAsync(UsuarioId,ct)).FirstOrDefault(x=>x.IdOferta==id);
        return oferta is null?NotFound():Ok(oferta);
    }
    [Authorize(Roles="Ciudadano,Cooperativa"),HttpPatch("ofertas/{id:int}/cancelar"),ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelarOferta(int id,CancellationToken ct)=>
        await Responder(await _intercambios.CancelarOfertaAsync(id,UsuarioId,ct),"Ofertas","Cancelar");
    [Authorize(Roles="Ciudadano"),HttpPatch("ofertas/{id:int}/rechazar"),ValidateAntiForgeryToken]
    public async Task<IActionResult> Rechazar(int id,CancellationToken ct)=>
        await Responder(await _intercambios.RechazarAsync(id,UsuarioId,ct),"Ofertas","Rechazar");
    [Authorize(Roles="Ciudadano"),HttpPatch("ofertas/{id:int}/aceptar"),ValidateAntiForgeryToken]
    public async Task<IActionResult> Aceptar(int id,CancellationToken ct)=>
        await Responder(await _intercambios.AceptarAsync(id,UsuarioId,ct),"Intercambios","Acordar");
    [Authorize(Roles="Ciudadano,Cooperativa"),HttpGet("mis-intercambios")]
    public Task<List<IntercambioDto>> MisIntercambios(CancellationToken ct)=>_intercambios.MisIntercambiosAsync(UsuarioId,ct);
    [Authorize(Roles="Ciudadano,Cooperativa"),HttpGet("acuerdos/{id:int}")]
    public async Task<IActionResult> DetalleIntercambio(int id,CancellationToken ct)
    {
        var intercambio=(await _intercambios.MisIntercambiosAsync(UsuarioId,ct)).FirstOrDefault(x=>x.IdIntercambio==id);
        return intercambio is null?NotFound():Ok(intercambio);
    }
    [Authorize(Roles="Ciudadano"),HttpPost("acuerdos/{id:int}/completar"),ValidateAntiForgeryToken]
    public async Task<IActionResult> Completar(int id,[FromBody] IntercambioCerrarRequest r,CancellationToken ct)
    {
        try { return await Responder(await _intercambios.CompletarAsync(id,UsuarioId,r,ct),"Intercambios","Completar"); }
        catch(Exception ex){
            _logger.LogError(ex,"Error cerrando intercambio {Id}, usuario {UsuarioId}. Trace={Trace}",id,UsuarioId,HttpContext.TraceIdentifier);
            return StatusCode(500,new {mensaje="No se pudo completar el intercambio. Revisá el registro del servidor.",referencia=HttpContext.TraceIdentifier});
        }
    }
    [Authorize(Roles="Ciudadano,Cooperativa"),HttpPatch("acuerdos/{id:int}/cancelar"),ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelarAcuerdo(int id,CancellationToken ct)=>
        await Responder(await _intercambios.CancelarIntercambioAsync(id,UsuarioId,ct),"Intercambios","Cancelar");

    private async Task<IActionResult> Responder(OperacionResultado res,string tabla,string accion)
    {
        if (!res.Exito) return BadRequest(new {mensaje=res.Mensaje});
        await _auditoria.RegistrarAsync(UsuarioId,tabla,res.Id?.ToString(),accion,res.Mensaje);
        return Ok(res);
    }
}
