using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EcoCircular.Web.Controllers;
[Authorize(Roles="Cooperativa")]
public class PanelCooperativaController : Controller {
    [HttpGet] public IActionResult Index(int? id) { ViewData["Title"] = "Panel de cooperativa"; return View(); }
    [HttpGet] public IActionResult MiOrganizacion(int? id) { ViewData["Title"] = "Mi cooperativa"; return View(); }
    [HttpGet] public IActionResult EditarOrganizacion(int? id) { ViewData["Title"] = "Actualizar cooperativa"; return View(); }
    [HttpGet] public IActionResult MisCentros(int? id) { ViewData["Title"] = "Mis centros de acopio"; return View(); }
    [HttpGet] public IActionResult EditarCentro(int? id) { ViewData["Title"] = "Actualizar datos del centro"; return View(); }
    [HttpGet] public IActionResult Recolecciones(int? id) { ViewData["Title"] = "Solicitudes por atender"; return View(); }
    [HttpGet] public IActionResult AtenderRecoleccion(int? id) { ViewData["Title"] = "Atender solicitud"; return View(); }
    [HttpGet] public IActionResult EntregaDirecta(int? id) { ViewData["Title"] = "Registrar entrega directa"; return View(); }
    [HttpGet] public IActionResult Materiales(int? id) { ViewData["Title"] = "Materiales gestionados"; return View(); }
    [HttpGet] public IActionResult Reportes(int? id) { ViewData["Title"] = "Reportes de la cooperativa"; return View(); }
}
