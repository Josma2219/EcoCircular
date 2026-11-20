using Microsoft.AspNetCore.Mvc;
namespace EcoCircular.Web.Controllers;
public class EstadisticasController : Controller {
    [HttpGet] public IActionResult Index(int? id) { ViewData["Title"] = "Nuestro impacto ambiental"; return View(); }
}
