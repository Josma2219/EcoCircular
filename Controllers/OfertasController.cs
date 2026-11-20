using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EcoCircular.Web.Controllers;
[Authorize(Roles="Ciudadano,Cooperativa")]
public class OfertasController : Controller {
    [HttpGet] public IActionResult Enviar(int? id) { ViewData["Title"] = "Enviar oferta"; return View(); }
    [HttpGet] public IActionResult Recibidas(int? id) { ViewData["Title"] = "Ofertas recibidas"; return View(); }
    [HttpGet] public IActionResult Enviadas(int? id) { ViewData["Title"] = "Mis ofertas enviadas"; return View(); }
    [HttpGet] public IActionResult Detalle(int? id) { ViewData["Title"] = "Detalle de oferta"; return View(); }
}
