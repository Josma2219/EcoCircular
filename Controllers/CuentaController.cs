using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EcoCircular.Web.Controllers;
public class CuentaController : Controller
{
    [AllowAnonymous, HttpGet] public IActionResult Ingresar() => User.Identity?.IsAuthenticated == true ? RedirectToAction("Index", User.IsInRole("Administrador") ? "Administracion" : User.IsInRole("Cooperativa") ? "PanelCooperativa" : "Usuario") : View();
    [AllowAnonymous, HttpGet] public IActionResult Registro() => User.Identity?.IsAuthenticated == true ? RedirectToAction("Index", "Usuario") : View();
    [Authorize, HttpGet] public IActionResult Perfil() => View();
    [Authorize, HttpGet] public IActionResult CambiarContrasena() => View();
}
