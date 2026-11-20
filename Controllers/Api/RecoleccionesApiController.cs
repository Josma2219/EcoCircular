using System.Security.Claims;
using EcoCircular.Web.Models.Backend;
using EcoCircular.Web.Services.Backend;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EcoCircular.Web.Controllers.Api;
[ApiController,Route("api/recolecciones")]
public sealed class RecoleccionesApiController : ControllerBase
{
 private readonly RecoleccionesService _s;private readonly OrganizacionesService _org;private readonly AuditoriaService _a;
 public RecoleccionesApiController(RecoleccionesService s,OrganizacionesService org,AuditoriaService a){_s=s;_org=org;_a=a;}
 int UsuarioId=>int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
 [Authorize(Roles="Ciudadano"),HttpGet("mis-solicitudes")]public Task<List<Dictionary<string,object?>>> Mias(CancellationToken ct)=>_s.MisSolicitudes(UsuarioId,ct);
 [Authorize(Roles="Ciudadano"),HttpPost("solicitudes"),ValidateAntiForgeryToken]public async Task<IActionResult> Crear([FromBody]SolicitudGuardar r,CancellationToken ct){var id=await _s.Crear(UsuarioId,r,ct);if(id==0)return BadRequest(new{mensaje="Centro o material no admitido, o cantidad inválida."});await _a.RegistrarAsync(UsuarioId,"SolicitudesRecoleccion",id.ToString(),"Crear","Solicitud enviada");return Ok(new{id});}
 [Authorize(Roles="Ciudadano"),HttpPatch("solicitudes/{id:int}/cancelar"),ValidateAntiForgeryToken]public async Task<IActionResult> Cancelar(int id,CancellationToken ct)=>await _s.Cancelar(UsuarioId,id,ct)>0?Ok():BadRequest(new{mensaje="La solicitud no puede cancelarse."});
 [Authorize(Roles="Cooperativa"),HttpGet("cooperativa")]public async Task<IActionResult> Pendientes(CancellationToken ct){var id=await _org.CooperativaDelUsuario(UsuarioId,ct);return id is null or 0?NotFound():Ok(await _s.PendientesCooperativa(id.Value,ct));}
 [Authorize(Roles="Cooperativa"),HttpPatch("solicitudes/{id:int}/estado"),ValidateAntiForgeryToken]public async Task<IActionResult> Cambiar(int id,[FromBody]CambiarEstado r,CancellationToken ct)=>await _s.CambiarEstado(UsuarioId,id,r.Estado,ct)>0?Ok():BadRequest(new{mensaje="Transición no permitida."});
 [Authorize(Roles="Cooperativa"),HttpPost("solicitudes/{id:int}/completar"),ValidateAntiForgeryToken]public async Task<IActionResult> Completar(int id,[FromBody]RecoleccionCompletar r,CancellationToken ct){if(!await _s.Completar(UsuarioId,id,r,ct))return BadRequest(new{mensaje="Solicitud no aceptada, peso inválido o ya completada."});await _a.RegistrarAsync(UsuarioId,"SolicitudesRecoleccion",id.ToString(),"Editar","Completada");return Ok();}
 [Authorize(Roles="Cooperativa"),HttpPost("entrega-directa"),ValidateAntiForgeryToken]public async Task<IActionResult> Entrega([FromBody]EntregaDirectaGuardar r,CancellationToken ct)=>await _s.EntregaDirecta(UsuarioId,r,ct)?Ok():BadRequest(new{mensaje="Centro, material, peso o fecha inválida."});
 public sealed record CambiarEstado(string Estado);
}
