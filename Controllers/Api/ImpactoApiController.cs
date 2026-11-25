using System.Security.Claims;
using EcoCircular.Web.Models.Backend;
using EcoCircular.Web.Services.Backend;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EcoCircular.Web.Controllers.Api;
[ApiController,Route("api/impacto")]
public sealed class ImpactoApiController : ControllerBase
{
 private readonly ImpactoService _s;private readonly OrganizacionesService _org;private readonly AuditoriaService _a;
 public ImpactoApiController(ImpactoService s,OrganizacionesService org,AuditoriaService a){_s=s;_org=org;_a=a;}
 [HttpGet("resumen")]public async Task<IActionResult> Resumen([FromQuery]DateTime? desde,[FromQuery]DateTime? hasta,[FromQuery]int? centro,[FromQuery]int? categoria,[FromQuery]int? material,[FromQuery]int? cooperativa,CancellationToken ct){if(cooperativa.HasValue && !User.IsInRole("Administrador"))return Forbid();try{return Ok(await _s.Resumen(desde,hasta,centro,cooperativa,ct,categoria,material));}catch(ArgumentException e){return BadRequest(new{mensaje=e.Message});}}
 [Authorize(Roles="Cooperativa"),HttpGet("mi-cooperativa")]public async Task<IActionResult> ResumenCoop([FromQuery]DateTime? desde,[FromQuery]DateTime? hasta,[FromQuery]int? centro,[FromQuery]int? categoria,[FromQuery]int? material,CancellationToken ct){var id=int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);var co=await _org.CooperativaDelUsuario(id,ct);if(co is null or 0)return NotFound();try{return Ok(await _s.Resumen(desde,hasta,centro,co,ct,categoria,material));}catch(ArgumentException e){return BadRequest(new{mensaje=e.Message});}}
 [Authorize(Roles="Administrador"),HttpGet("factores")]public Task<List<Dictionary<string,object?>>> Factores(CancellationToken ct)=>_s.Factores(ct);
 [Authorize(Roles="Administrador"),HttpPost("factores"),ValidateAntiForgeryToken]public async Task<IActionResult> Factor([FromBody]FactorGuardar r,CancellationToken ct){if(!await _s.GuardarFactor(r,ct))return BadRequest(new{mensaje="Datos inválidos."});await _a.RegistrarAsync(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!),"FactoresImpacto",null,"Crear","Factor ambiental");return Ok();}
 [Authorize(Roles="Administrador"),HttpPut("factores/{id:int}"),ValidateAntiForgeryToken]
 public async Task<IActionResult> EditarFactor(int id,[FromBody]FactorGuardar r,CancellationToken ct)
 {
   if(!await _s.EditarFactor(id,r,ct))return BadRequest(new{mensaje="Factor inexistente, datos inválidos o vigencia superpuesta."});
   await _a.RegistrarAsync(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!),"FactoresImpacto",id.ToString(),"Editar","Factor ambiental");
   return Ok();
 }
 [Authorize(Roles="Administrador"),HttpGet("auditoria")]public Task<List<Dictionary<string,object?>>> Auditoria(CancellationToken ct)=>_s.Auditoria(ct);
 [Authorize(Roles="Administrador"),HttpGet("errores")]public Task<List<Dictionary<string,object?>>> Errores(CancellationToken ct)=>_s.Errores(ct);
 [Authorize(Roles="Administrador"),HttpGet("movimientos")]public Task<List<Dictionary<string,object?>>> Movimientos(CancellationToken ct)=>_s.Movimientos(null,ct);
 [Authorize(Roles="Cooperativa"),HttpGet("movimientos-cooperativa")]public async Task<IActionResult> MovimientosCooperativa(CancellationToken ct){var user=int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);var co=await _org.CooperativaDelUsuario(user,ct);return co is null or 0?NotFound():Ok(await _s.Movimientos(co,ct));}
}
