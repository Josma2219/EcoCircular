using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EcoCircular.Web.Controllers;
[Authorize(Roles="Ciudadano,Cooperativa")]
public class IntercambiosController : Controller {
    [HttpGet] public IActionResult Index(int? id) { ViewData["Title"] = "Mis intercambios"; return View(); }
    [HttpGet] public IActionResult Detalle(int? id) { ViewData["Title"] = "Seguimiento del intercambio"; return View(); }
    [HttpGet] public IActionResult Cerrar(int? id) { ViewData["Title"] = "Finalizar intercambio"; return View(); }
}
