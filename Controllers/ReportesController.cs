using Microsoft.AspNetCore.Mvc;
namespace EcoCircular.Web.Controllers;
public class ReportesController : Controller {
    [HttpGet] public IActionResult Index(int? id) { ViewData["Title"] = "Reportes ambientales"; return View(); }
}
