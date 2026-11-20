using Microsoft.AspNetCore.Mvc;
namespace EcoCircular.Web.Controllers;
public class CentrosAcopioController : Controller {
    [HttpGet] public IActionResult Index(int? id) { ViewData["Title"] = "Centros de acopio"; return View(); }
    [HttpGet] public IActionResult Detalle(int? id) { ViewData["Title"] = "Información del centro"; return View(); }
    [HttpGet] public IActionResult Mapa(int? id) { ViewData["Title"] = "Mapa de centros de acopio"; return View(); }
    [HttpGet] public IActionResult Cercanos(int? id) { ViewData["Title"] = "Centros cercanos"; return View(); }
}
