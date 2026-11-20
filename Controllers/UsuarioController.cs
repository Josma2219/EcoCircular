using Microsoft.AspNetCore.Mvc;
namespace EcoCircular.Web.Controllers;
public class UsuarioController : Controller {
    [HttpGet] public IActionResult Index(int? id) { ViewData["Title"] = "Mi espacio EcoCircular"; return View(); }
}
