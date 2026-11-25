using Microsoft.AspNetCore.Http;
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
 [Authorize(Roles="Administrador"),HttpGet("administracion/cooperativas")]
 public Task<List<Dictionary<string,object?>>> CooperativasAdmin(CancellationToken ct)=>_s.CooperativasAdministracion(ct);
 [Authorize(Roles="Administrador"),HttpGet("administracion/centros")]
 public Task<List<Dictionary<string,object?>>> CentrosAdmin(CancellationToken ct)=>_s.CentrosAdministracion(ct);
 [Authorize(Roles="Cooperativa"),HttpGet("mis-cooperativas")]
 public Task<List<Dictionary<string,object?>>> MisCooperativas(CancellationToken ct) => _s.MiOrganizacion(UsuarioId,ct);
 [Authorize(Roles="Cooperativa"),HttpPost("seleccionar-cooperativa"),ValidateAntiForgeryToken]
 public async Task<IActionResult> SeleccionarCooperativa([FromBody]SeleccionCooperativa solicitud,CancellationToken ct)
 {
   var organizaciones=await _s.MiOrganizacion(UsuarioId,ct);
   if(!organizaciones.Any(o=>Convert.ToInt32(o["idCooperativa"])==solicitud.IdCooperativa))return Forbid();
   Response.Cookies.Append("EcoCircular.Coop",solicitud.IdCooperativa.ToString(),new CookieOptions{
     HttpOnly=true,Secure=Request.IsHttps,SameSite=SameSiteMode.Lax,IsEssential=true,Path="/"});
   return Ok(new{mensaje="Cooperativa seleccionada."});
 }
 public sealed record SeleccionCooperativa(int IdCooperativa);
 [Authorize(Roles="Cooperativa"),HttpGet("mi-organizacion")]
 public async Task<IActionResult> MiOrganizacion(CancellationToken ct){
   var id=await _s.CooperativaDelUsuario(UsuarioId,ct);
   var datos=await _s.MiOrganizacion(UsuarioId,ct);
   var actual=datos.FirstOrDefault(o=>id.HasValue && Convert.ToInt32(o["idCooperativa"])==id.Value);
   return actual is null?NotFound(new{mensaje="No existe una cooperativa activa vinculada."}):Ok(actual);
 }
 [Authorize(Roles="Cooperativa"),HttpPut("mi-organizacion"),ValidateAntiForgeryToken]
 public async Task<IActionResult> EditarMiOrganizacion([FromBody]CooperativaPerfilEditar r,CancellationToken ct){if(!await _s.ActualizarMiOrganizacion(UsuarioId,r,ct))return BadRequest(new{mensaje="Organización no vinculada o datos inválidos."});await _a.RegistrarAsync(UsuarioId,"Cooperativas",null,"Editar","Perfil de mi organización");return Ok();}
 [HttpGet("centros/{id:int}/materiales")] public Task<List<Dictionary<string,object?>>> MatCentro(int id,CancellationToken ct)=>_s.MaterialesCentro(id,ct);
 [HttpGet("cooperativas/{id:int}/materiales")] public Task<List<Dictionary<string,object?>>> MatCoop(int id,CancellationToken ct)=>_s.MaterialesCooperativa(id,ct);
 [Authorize(Roles="Administrador,Cooperativa"),HttpGet("mi-cooperativa")] public async Task<IActionResult> MiCooperativa(CancellationToken ct){var id=await _s.CooperativaDelUsuario(UsuarioId,ct);return id is null or 0?NotFound(new{mensaje="No existe una cooperativa vinculada."}):Ok(new{idCooperativa=id});}
 [Authorize(Roles="Administrador"),HttpGet("cooperativas/{id:int}/miembros")] public Task<List<Dictionary<string,object?>>> Miembros(int id,CancellationToken ct)=>_s.Miembros(id,ct);
 [Authorize(Roles="Administrador"),HttpPost("cooperativas"),ValidateAntiForgeryToken] public async Task<IActionResult> CrearCoop([FromBody]CooperativaGuardar r,CancellationToken ct){var id=await _s.GuardarCooperativa(null,r,ct);await _a.RegistrarAsync(UsuarioId,"Cooperativas",id.ToString(),"Crear",r.Nombre);return Ok(new{id});}
 [Authorize(Roles="Administrador"),HttpPost("cooperativas/con-responsable"),ValidateAntiForgeryToken]
 public async Task<IActionResult> CrearConResponsable([FromBody]CooperativaConResponsableGuardar r,CancellationToken ct)
 {
   if(r.Cooperativa is null || r.IdResponsable<=0)return BadRequest(new{mensaje="Se requiere cooperativa y responsable válido."});
   var id=await _s.CrearConResponsable(r.Cooperativa,r.IdResponsable,r.Cargo,ct);
   if(id==0)return BadRequest(new{mensaje="El responsable debe ser un usuario activo con rol Cooperativa."});
   await _a.RegistrarAsync(UsuarioId,"Cooperativas",id.ToString(),"Crear","Alta de cooperativa con responsable");
   return Ok(new{id});
 }
 [Authorize(Roles="Administrador"),HttpPut("cooperativas/{id:int}"),ValidateAntiForgeryToken] public async Task<IActionResult> EditarCoop(int id,[FromBody]CooperativaGuardar r,CancellationToken ct){var result=await _s.GuardarCooperativa(id,r,ct);if(result==0)return NotFound();await _a.RegistrarAsync(UsuarioId,"Cooperativas",id.ToString(),"Editar",r.Nombre);return Ok(new{id});}
 [Authorize(Roles="Administrador"),HttpPatch("cooperativas/{id:int}/estado"),ValidateAntiForgeryToken]public async Task<IActionResult> EstadoCoop(int id,[FromBody]EstadoRequest r,CancellationToken ct)=>await _s.EstadoCooperativa(id,r.Activo,ct)>0?Ok():NotFound();
 [Authorize(Roles="Administrador"),HttpPost("centros"),ValidateAntiForgeryToken] public async Task<IActionResult> CrearCentro([FromBody]CentroGuardar r,CancellationToken ct){if(!Coords(r))return BadRequest(new{mensaje="Coordenadas inválidas."});var id=await _s.GuardarCentro(null,r,ct);await _a.RegistrarAsync(UsuarioId,"CentrosAcopio",id.ToString(),"Crear",r.Nombre);return Ok(new{id});}
 [Authorize(Roles="Administrador"),HttpPut("centros/{id:int}"),ValidateAntiForgeryToken] public async Task<IActionResult> EditarCentro(int id,[FromBody]CentroGuardar r,CancellationToken ct){if(!Coords(r))return BadRequest(new{mensaje="Coordenadas inválidas."});var result=await _s.GuardarCentro(id,r,ct);if(result==0)return NotFound();await _a.RegistrarAsync(UsuarioId,"CentrosAcopio",id.ToString(),"Editar",r.Nombre);return Ok(new{id});}
 [Authorize(Roles="Administrador"),HttpPatch("centros/{id:int}/estado"),ValidateAntiForgeryToken]public async Task<IActionResult> EstadoCentro(int id,[FromBody]EstadoRequest r,CancellationToken ct)=>await _s.EstadoCentro(id,r.Activo,ct)>0?Ok():NotFound();
 [Authorize(Roles="Administrador"),HttpPatch("cooperativas/{id:int}/miembros/{miembro:int}/estado"),ValidateAntiForgeryToken]
 public async Task<IActionResult> CambiarEstadoMiembro(int id,int miembro,[FromBody]EstadoRequest r,CancellationToken ct)
 {
   var rows=await _s.EstadoMiembro(id,miembro,r.Activo,ct);
   if(rows<1)return NotFound();
   await _a.RegistrarAsync(UsuarioId,"MiembrosCooperativa",miembro.ToString(),r.Activo?"Activar":"Desactivar","Cooperativa: "+id);
   return Ok();
 }
 [Authorize(Roles="Administrador"),HttpPost("miembros"),ValidateAntiForgeryToken]public async Task<IActionResult> VincularMiembro([FromBody]MiembroGuardar r,CancellationToken ct)=>await _s.VincularMiembro(r,ct)?Ok():BadRequest(new{mensaje="El usuario debe tener rol Cooperativa."});
 [Authorize(Roles="Administrador,Cooperativa"),HttpPost("cooperativas/{id:int}/materiales"),ValidateAntiForgeryToken]
 public async Task<IActionResult> VincularMaterial(int id,[FromBody]MaterialVinculo r,CancellationToken ct)
 {
   if(id<=0)return BadRequest(new{mensaje="Seleccioná una cooperativa válida antes de agregar materiales."});
   if(r.IdMaterial<=0)return BadRequest(new{mensaje="Seleccioná un material antes de presionar Agregar."});
   if(await _s.AsociarMaterial(User.IsInRole("Administrador")?null:UsuarioId,id,r,false,null,ct))
       return Ok(new{mensaje="Material agregado a la cooperativa."});
   return BadRequest(new{mensaje="No se pudo asociar el material. Comprobá que esté activo, que no esté asociado previamente y que tengas permisos sobre esta cooperativa."});
 }
 [Authorize(Roles="Administrador,Cooperativa"),HttpDelete("cooperativas/{id:int}/materiales/{material:int}"),ValidateAntiForgeryToken]
 public async Task<IActionResult> QuitarMaterial(int id,int material,CancellationToken ct)=>await _s.QuitarMaterial(User.IsInRole("Administrador")?null:UsuarioId,id,material,ct)?Ok():BadRequest(new{mensaje="Material no asociado o sin permisos."});
 [Authorize(Roles="Administrador,Cooperativa"),HttpPut("centros/{id:int}/datos-cooperativa"),ValidateAntiForgeryToken]
 public async Task<IActionResult> DatosCooperativa(int id,[FromBody]CentroCoopEditar r,CancellationToken ct)
 {
   var estado=await _s.ActualizarCentroDeCooperativa(UsuarioId,id,r.Horario,r.Materiales??Array.Empty<int>(),ct);
   return estado switch
   {
     EstadoActualizacionCentro.Actualizado => Ok(new {mensaje="Centro actualizado correctamente."}),
     EstadoActualizacionCentro.SinPermiso => Forbid(),
     EstadoActualizacionCentro.RecoleccionesAbiertas => Conflict(new {
       mensaje="No se puede quitar el material porque tiene solicitudes de recolección pendientes o aceptadas. Completá o cerrá esas solicitudes antes de retirarlo."}),
     EstadoActualizacionCentro.MaterialInvalido => BadRequest(new {
       mensaje="Uno de los materiales seleccionados no está disponible. Revisá la selección."}),
     _ => StatusCode(500,new {mensaje="No se pudo actualizar el centro."})
   };
 }
 static bool Coords(CentroGuardar r)=>r.Latitud is >=-90 and <=90 && r.Longitud is >=-180 and <=180;
 public sealed record EstadoRequest(bool Activo);
 public sealed record CentroCoopEditar(string? Horario,int[]? Materiales);
}
