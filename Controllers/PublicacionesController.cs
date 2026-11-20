using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EcoCircular.Web.Controllers;
public class PublicacionesController : Controller
{
    [AllowAnonymous, HttpGet] public IActionResult Index() => View();
    [AllowAnonymous, HttpGet] public IActionResult Detalle(int? id) => id is > 0 ? View() : RedirectToAction(nameof(Index));
    [Authorize(Roles="Ciudadano"), HttpGet] public IActionResult Crear() => View();
    [Authorize(Roles="Ciudadano"), HttpGet] public IActionResult Editar(int? id) => id is > 0 ? View() : RedirectToAction(nameof(MisPublicaciones));
    [Authorize(Roles="Ciudadano"), HttpGet] public IActionResult MisPublicaciones() => View();
}
