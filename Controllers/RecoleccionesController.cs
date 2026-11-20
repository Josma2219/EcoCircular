using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EcoCircular.Web.Controllers;
public class RecoleccionesController : Controller {
    [HttpGet] public IActionResult Solicitar(int? id) { ViewData["Title"] = "Solicitar recolección"; return View(); }
    [Authorize(Roles="Ciudadano")]
    [HttpGet] public IActionResult MisSolicitudes(int? id) { ViewData["Title"] = "Mis recolecciones"; return View(); }
}
