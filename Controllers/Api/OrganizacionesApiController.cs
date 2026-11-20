using System.Security.Claims;
using EcoCircular.Web.Models.Backend;
using EcoCircular.Web.Services.Backend;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EcoCircular.Web.Controllers.Api;
[ApiController,Route("api/organizaciones")]
public sealed class OrganizacionesApiController : ControllerBase
{
 private readonly OrganizacionesService _s;private readonly AuditoriaService _a;
 public OrganizacionesApiController(OrganizacionesService s,AuditoriaService a){_s=s;_a=a;}
 int UsuarioId=>int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
 [HttpGet("cooperativas")] public Task<List<Dictionary<string,object?>>> Cooperativas([FromQuery]string? provincia,CancellationToken ct)=>_s.Cooperativas(provincia,ct);
 [HttpGet("centros")] public Task<List<Dictionary<string,object?>>> Centros([FromQuery]string? provincia,[FromQuery]int? material,[FromQuery]int? cooperativa,CancellationToken ct)=>_s.Centros(provincia,material,cooperativa,ct);
 [HttpGet("centros/{id:int}/materiales")] public Task<List<Dictionary<string,object?>>> MatCentro(int id,CancellationToken ct)=>_s.MaterialesCentro(id,ct);
 [HttpGet("cooperativas/{id:int}/materiales")] public Task<List<Dictionary<string,object?>>> MatCoop(int id,CancellationToken ct)=>_s.MaterialesCooperativa(id,ct);
 [Authorize(Roles="Administrador,Cooperativa"),HttpGet("mi-cooperativa")] public async Task<IActionResult> MiCooperativa(CancellationToken ct){var id=await _s.CooperativaDelUsuario(UsuarioId,ct);return id is null or 0?NotFound(new{mensaje="No existe una cooperativa vinculada."}):Ok(new{idCooperativa=id});}
 [Authorize(Roles="Administrador"),HttpGet("cooperativas/{id:int}/miembros")] public Task<List<Dictionary<string,object?>>> Miembros(int id,CancellationToken ct)=>_s.Miembros(id,ct);
 [Authorize(Roles="Administrador"),HttpPost("cooperativas"),ValidateAntiForgeryToken] public async Task<IActionResult> CrearCoop([FromBody]CooperativaGuardar r,CancellationToken ct){var id=await _s.GuardarCooperativa(null,r,ct);await _a.RegistrarAsync(UsuarioId,"Cooperativas",id.ToString(),"Crear",r.Nombre);return Ok(new{id});}
 [Authorize(Roles="Administrador"),HttpPut("cooperativas/{id:int}"),ValidateAntiForgeryToken] public async Task<IActionResult> EditarCoop(int id,[FromBody]CooperativaGuardar r,CancellationToken ct){var result=await _s.GuardarCooperativa(id,r,ct);if(result==0)return NotFound();await _a.RegistrarAsync(UsuarioId,"Cooperativas",id.ToString(),"Editar",r.Nombre);return Ok(new{id});}
 [Authorize(Roles="Administrador"),HttpPatch("cooperativas/{id:int}/estado"),ValidateAntiForgeryToken]public async Task<IActionResult> EstadoCoop(int id,[FromBody]EstadoRequest r,CancellationToken ct)=>await _s.EstadoCooperativa(id,r.Activo,ct)>0?Ok():NotFound();
 [Authorize(Roles="Administrador"),HttpPost("centros"),ValidateAntiForgeryToken] public async Task<IActionResult> CrearCentro([FromBody]CentroGuardar r,CancellationToken ct){if(!Coords(r))return BadRequest(new{mensaje="Coordenadas inválidas."});var id=await _s.GuardarCentro(null,r,ct);await _a.RegistrarAsync(UsuarioId,"CentrosAcopio",id.ToString(),"Crear",r.Nombre);return Ok(new{id});}
 [Authorize(Roles="Administrador"),HttpPut("centros/{id:int}"),ValidateAntiForgeryToken] public async Task<IActionResult> EditarCentro(int id,[FromBody]CentroGuardar r,CancellationToken ct){if(!Coords(r))return BadRequest(new{mensaje="Coordenadas inválidas."});var result=await _s.GuardarCentro(id,r,ct);if(result==0)return NotFound();await _a.RegistrarAsync(UsuarioId,"CentrosAcopio",id.ToString(),"Editar",r.Nombre);return Ok(new{id});}
 [Authorize(Roles="Administrador"),HttpPatch("centros/{id:int}/estado"),ValidateAntiForgeryToken]public async Task<IActionResult> EstadoCentro(int id,[FromBody]EstadoRequest r,CancellationToken ct)=>await _s.EstadoCentro(id,r.Activo,ct)>0?Ok():NotFound();
 [Authorize(Roles="Administrador"),HttpPost("miembros"),ValidateAntiForgeryToken]public async Task<IActionResult> VincularMiembro([FromBody]MiembroGuardar r,CancellationToken ct)=>await _s.VincularMiembro(r,ct)?Ok():BadRequest(new{mensaje="El usuario debe tener rol Cooperativa."});
 [Authorize(Roles="Administrador,Cooperativa"),HttpPost("cooperativas/{id:int}/materiales"),ValidateAntiForgeryToken]public async Task<IActionResult> VincularMaterial(int id,[FromBody]MaterialVinculo r,CancellationToken ct)=>await _s.AsociarMaterial(User.IsInRole("Administrador")?null:UsuarioId,id,r,false,null,ct)?Ok():BadRequest(new{mensaje="Material inválido o sin permisos."});
 [Authorize(Roles="Administrador,Cooperativa"),HttpPut("centros/{id:int}/datos-cooperativa"),ValidateAntiForgeryToken]public async Task<IActionResult> DatosCooperativa(int id,[FromBody]CentroCoopEditar r,CancellationToken ct)=>await _s.ActualizarCentroDeCooperativa(UsuarioId,id,r.Horario,r.Materiales??Array.Empty<int>(),ct)?Ok():Forbid();
 static bool Coords(CentroGuardar r)=>r.Latitud is >=-90 and <=90 && r.Longitud is >=-180 and <=180;
 public sealed record EstadoRequest(bool Activo);
 public sealed record CentroCoopEditar(string? Horario,int[]? Materiales);
}
