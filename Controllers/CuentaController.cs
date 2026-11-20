using Microsoft.AspNetCore.Mvc;
namespace EcoCircular.Web.Controllers;
public class CuentaController : Controller {
    [HttpGet] public IActionResult Ingresar(int? id) { ViewData["Title"] = "Iniciar sesión"; return View(); }
    [HttpGet] public IActionResult Registro(int? id) { ViewData["Title"] = "Crear una cuenta"; return View(); }
    [HttpGet] public IActionResult Perfil(int? id) { ViewData["Title"] = "Mi perfil"; return View(); }
    [HttpGet] public IActionResult CambiarContrasena(int? id) { ViewData["Title"] = "Cambiar contraseña"; return View(); }
}
