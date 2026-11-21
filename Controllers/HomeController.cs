using System.Diagnostics;
using EcoCircular.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace EcoCircular.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel
    {
        RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
    });
    [HttpGet] public IActionResult Buscar() { ViewData["Title"] = "Buscar"; return View(); }
}
