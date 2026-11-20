using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EcoCircular.Web.Controllers;
[Authorize(Roles="Administrador")]
public class AdministracionController : Controller {
    [HttpGet] public IActionResult Index(int? id) { ViewData["Title"] = "Resumen administrativo"; return View(); }
    [HttpGet] public IActionResult Usuarios(int? id) { ViewData["Title"] = "Gestión de usuarios"; return View(); }
    [HttpGet] public IActionResult EditarUsuario(int? id) { ViewData["Title"] = "Editar usuario y rol"; return View(); }
    [HttpGet] public IActionResult Categorias(int? id) { ViewData["Title"] = "Categorías de materiales"; return View(); }
    [HttpGet] public IActionResult Materiales(int? id) { ViewData["Title"] = "Catálogo de materiales"; return View(); }
    [HttpGet] public IActionResult Unidades(int? id) { ViewData["Title"] = "Unidades de medida"; return View(); }
    [HttpGet] public IActionResult Publicaciones(int? id) { ViewData["Title"] = "Supervisar publicaciones"; return View(); }
    [HttpGet] public IActionResult Cooperativas(int? id) { ViewData["Title"] = "Administrar cooperativas"; return View(); }
    [HttpGet] public IActionResult EditarCooperativa(int? id) { ViewData["Title"] = "Registrar o editar cooperativa"; return View(); }
    [HttpGet] public IActionResult Miembros(int? id) { ViewData["Title"] = "Miembros de cooperativas"; return View(); }
    [HttpGet] public IActionResult Centros(int? id) { ViewData["Title"] = "Administrar centros de acopio"; return View(); }
    [HttpGet] public IActionResult EditarCentro(int? id) { ViewData["Title"] = "Registrar o editar centro"; return View(); }
    [HttpGet] public IActionResult Factores(int? id) { ViewData["Title"] = "Factores de impacto ambiental"; return View(); }
    [HttpGet] public IActionResult EditarFactor(int? id) { ViewData["Title"] = "Registrar factor ambiental"; return View(); }
    [HttpGet] public IActionResult Auditoria(int? id) { ViewData["Title"] = "Auditoría de acciones"; return View(); }
    [HttpGet] public IActionResult Errores(int? id) { ViewData["Title"] = "Bitácora de errores"; return View(); }
    [HttpGet] public IActionResult Movimientos(int? id) { ViewData["Title"] = "Movimientos de reciclaje"; return View(); }
    [HttpGet] public IActionResult Reportes(int? id) { ViewData["Title"] = "Reportes generales"; return View(); }
}
