using Microsoft.AspNetCore.Mvc;
namespace EcoCircular.Web.Controllers;
public class PublicacionesController : Controller {
    [HttpGet] public IActionResult Index(int? id) { ViewData["Title"] = "Explorar materiales"; return View(); }
    [HttpGet] public IActionResult Detalle(int? id) { ViewData["Title"] = "Detalle del material"; return View(); }
    [HttpGet] public IActionResult Crear(int? id) { ViewData["Title"] = "Publicar material"; return View(); }
    [HttpGet] public IActionResult Editar(int? id) { ViewData["Title"] = "Editar publicación"; return View(); }
    [HttpGet] public IActionResult MisPublicaciones(int? id) { ViewData["Title"] = "Mis publicaciones"; return View(); }
}
