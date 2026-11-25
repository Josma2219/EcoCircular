using Microsoft.AspNetCore.Mvc;
using System.Net.Http;
using System.Text.Json;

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
        provincia is >= 1 and <= 7 ? Obtener($"provincia/{provincia}/cantones.json",ct) : Task.FromResult<IActionResult>(BadRequest(new { mensaje = "Seleccioná una provincia válida." }));

    [HttpGet("distritos/{provincia:int}/{canton:int}")]
    public Task<IActionResult> Distritos(int provincia,int canton,CancellationToken ct) =>
        provincia is >= 1 and <= 7 && canton is >= 1 and <= 99 ? Obtener($"provincia/{provincia}/canton/{canton}/distritos.json",ct) : Task.FromResult<IActionResult>(BadRequest(new { mensaje = "Seleccioná una provincia y un cantón válidos." }));

    // Los proveedores comparten las mismas rutas y el formato { "id": "Nombre" }.
    // Fallback externo para evitar indisponibilidad por una sola API pública.
    private static readonly string[] Proveedores =
    {
        "https://ubicaciones.paginasweb.cr/",
        "https://ubicaciones-cr.ryze-cr.workers.dev/"
    };

    private async Task<IActionResult> Obtener(string ruta, CancellationToken ct)
    {
        foreach (var proveedor in Proveedores)
        {
            try
            {
                using var respuesta = await Client.GetAsync(proveedor + ruta, ct);
                if (!respuesta.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Proveedor territorial {Proveedor} devolvió HTTP {Codigo} para {Ruta}",
                        proveedor, (int)respuesta.StatusCode, ruta);
                    continue;
                }
                var json = await respuesta.Content.ReadAsStringAsync(ct);
                using var documento = JsonDocument.Parse(json);
                if (documento.RootElement.ValueKind != JsonValueKind.Object)
                {
                    _logger.LogWarning("Formato territorial inesperado en {Proveedor}", proveedor);
                    continue;
                }
                return Content(json, "application/json; charset=utf-8");
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw; // El cliente cerró la solicitud; no seguir consultando proveedores.
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                _logger.LogWarning(ex, "Proveedor territorial no disponible {Proveedor} {Ruta}", proveedor, ruta);
            }
        }
        return StatusCode(503, new { mensaje = "Catálogo de ubicaciones temporalmente no disponible. Intentá de nuevo." });
    }
}
