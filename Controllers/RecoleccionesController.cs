using Microsoft.AspNetCore.Mvc;
namespace EcoCircular.Web.Controllers;
public class RecoleccionesController : Controller {
    [HttpGet] public IActionResult Solicitar(int? id) { ViewData["Title"] = "Solicitar recolección"; return View(); }
    [HttpGet] public IActionResult MisSolicitudes(int? id) { ViewData["Title"] = "Mis recolecciones"; return View(); }
}
