using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EcoCircular.Web.Controllers;
[Authorize(Roles="Ciudadano")]
public class UsuarioController : Controller {
    [HttpGet] public IActionResult Index(int? id) { ViewData["Title"] = "Mi espacio EcoCircular"; return View(); }
}
