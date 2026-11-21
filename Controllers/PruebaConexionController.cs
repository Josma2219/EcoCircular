using EcoCircular.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EcoCircular.Web.Controllers;

// Diagnóstico exclusivamente para desarrollo. No revela errores internos.
[Authorize(Roles = "Administrador")]
public sealed class PruebaConexionController : Controller
{
    private readonly EcoCircularContext _context;
    private readonly IWebHostEnvironment _environment;
    public PruebaConexionController(EcoCircularContext context, IWebHostEnvironment environment)
    { _context = context; _environment = environment; }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        if (!_environment.IsDevelopment()) return NotFound();
        return await _context.Database.CanConnectAsync(ct)
            ? Content("Conexión disponible.")
            : StatusCode(503, "No se pudo establecer conexión.");
    }
}
