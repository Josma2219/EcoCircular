using System.Security.Claims;
using EcoCircular.Web.Models.Backend;
using EcoCircular.Web.Services.Backend;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcoCircular.Web.Controllers.Api;

[ApiController]
[Route("api/intercambios")]
public sealed class ImagenesYContactoApiController : ControllerBase
{
    private readonly ImagenPublicacionService _imagenes;
    private readonly ContactoIntercambioService _contactos;
    private readonly AuditoriaService _auditoria;

    public ImagenesYContactoApiController(ImagenPublicacionService imagenes,
        ContactoIntercambioService contactos, AuditoriaService auditoria)
    {
        _imagenes = imagenes;
        _contactos = contactos;
        _auditoria = auditoria;
    }

    private int UsuarioId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("publicaciones/{id:int}/imagenes")]
    public async Task<IActionResult> Listar(int id, CancellationToken ct)
    {
        int? usuario = User.Identity?.IsAuthenticated == true ? UsuarioId : null;
        var resultado = await _imagenes.ListarAsync(id, usuario, User.IsInRole("Administrador"), ct);
        return resultado is null ? NotFound() : Ok(resultado);
    }

    [Authorize(Roles = "Ciudadano")]
    [HttpPost("publicaciones/{id:int}/imagenes")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(2_200_000)]
    public async Task<IActionResult> Agregar(int id, [FromForm] IFormFile archivo, CancellationToken ct)
        => await Responder(await _imagenes.SubirAsync(id, UsuarioId, archivo, ct), "ImagenesPublicacion", "Crear");

    [Authorize(Roles = "Ciudadano")]
    [HttpPatch("publicaciones/{id:int}/imagenes/{imagen:int}/principal")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Principal(int id, int imagen, CancellationToken ct)
        => await Responder(await _imagenes.PrincipalAsync(id, imagen, UsuarioId, ct), "ImagenesPublicacion", "Editar");

    [Authorize(Roles = "Ciudadano")]
    [HttpDelete("publicaciones/{id:int}/imagenes/{imagen:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Eliminar(int id, int imagen, CancellationToken ct)
        => await Responder(await _imagenes.EliminarAsync(id, imagen, UsuarioId, ct), "ImagenesPublicacion", "Eliminar");

    [Authorize(Roles = "Ciudadano,Cooperativa,Administrador")]
    [HttpGet("ofertas/{id:int}/contacto")]
    public async Task<IActionResult> Contacto(int id, CancellationToken ct)
    {
        var contacto = await _contactos.ConsultarAsync(id, UsuarioId, User.IsInRole("Administrador"), ct);
        return contacto is null ? NotFound() : Ok(contacto);
    }

    private async Task<IActionResult> Responder(OperacionResultado resultado, string tabla, string accion)
    {
        if (!resultado.Exito) return BadRequest(new { mensaje = resultado.Mensaje });
        await _auditoria.RegistrarAsync(UsuarioId, tabla, resultado.Id?.ToString(), accion, resultado.Mensaje);
        return Ok(resultado);
    }
}
