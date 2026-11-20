using Microsoft.AspNetCore.Mvc;
namespace EcoCircular.Web.Controllers;
public class CooperativasController : Controller {
    [HttpGet] public IActionResult Index(int? id) { ViewData["Title"] = "Cooperativas de Costa Rica"; return View(); }
    [HttpGet] public IActionResult Detalle(int? id) { ViewData["Title"] = "Conocer cooperativa"; return View(); }
}
