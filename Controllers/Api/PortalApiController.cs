using System.Security.Claims;
using EcoCircular.Web.Services.Backend;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EcoCircular.Web.Controllers.Api;
[ApiController,Route("api/portal"),Authorize]
public sealed class PortalApiController : ControllerBase
{
    private readonly PortalService _portal;
    public PortalApiController(PortalService portal)=>_portal=portal;
    int Id=>int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    [HttpGet("mi-resumen"),Authorize(Roles="Ciudadano")] public Task<object> Resumen(CancellationToken ct)=>_portal.MiResumen(Id,ct);
    [HttpGet("notificaciones")] public Task<List<object>> Notificaciones(CancellationToken ct)=>_portal.Notificaciones(Id,ct);
    [HttpPost("notificaciones/leidas"),ValidateAntiForgeryToken] public async Task<IActionResult> Todas(CancellationToken ct)=>Ok(new{marcadas=await _portal.MarcarTodas(Id,ct)});
    [HttpPost("notificaciones/leer"),ValidateAntiForgeryToken] public async Task<IActionResult> Leer([FromBody]LeerRequest r,CancellationToken ct)=>await _portal.MarcarLeida(Id,r.Clave,ct)?Ok():NotFound();
    public sealed record LeerRequest(string Clave);
}
