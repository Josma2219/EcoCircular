using Microsoft.AspNetCore.Mvc;
using System.Net.Http;

namespace EcoCircular.Web.Controllers.Api;

/// <summary>Consulta jerarquía territorial pública de Costa Rica a través del servidor.
/// No recibe URLs del usuario. Los datos dependen del proveedor público de ubicaciones.</summary>
[ApiController]
[Route("api/ubicaciones")]
public sealed class UbicacionesApiController : ControllerBase
{
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(12) };
    private readonly ILogger<UbicacionesApiController> _logger;
    public UbicacionesApiController(ILogger<UbicacionesApiController> logger) => _logger = logger;

    [HttpGet("provincias")]
    public Task<IActionResult> Provincias(CancellationToken ct) => Obtener("provincias.json", ct);

    [HttpGet("cantones/{provincia:int}")]
    public Task<IActionResult> Cantones(int provincia, CancellationToken ct) =>
        provincia is >= 1 and <= 7 ? Obtener($"provincia/{provincia}/cantones.json",ct) : Task.FromResult<IActionResult>(BadRequest());

    [HttpGet("distritos/{provincia:int}/{canton:int}")]
    public Task<IActionResult> Distritos(int provincia,int canton,CancellationToken ct) =>
        provincia is >= 1 and <= 7 && canton is >= 1 and <= 99 ? Obtener($"provincia/{provincia}/canton/{canton}/distritos.json",ct) : Task.FromResult<IActionResult>(BadRequest());

    private async Task<IActionResult> Obtener(string ruta,CancellationToken ct)
    {
        try
        {
            using var response=await Client.GetAsync("https://ubicaciones.paginasweb.cr/"+ruta,ct);
            if(!response.IsSuccessStatusCode) return StatusCode(503,new {mensaje="Catálogo territorial no disponible."});
            var json=await response.Content.ReadAsStringAsync(ct);
            return Content(json,"application/json; charset=utf-8");
        }
        catch(Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(ex,"No se pudo consultar la ubicación {Ruta}",ruta);
            return StatusCode(503,new {mensaje="No se pudo cargar el catálogo de ubicaciones. Intentá de nuevo."});
        }
    }
}
