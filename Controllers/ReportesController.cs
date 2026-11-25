using System.Security.Claims;
using EcoCircular.Web.Services.Backend;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcoCircular.Web.Controllers;

public class ReportesController : Controller
{
    private readonly ImpactoService _impacto;
    private readonly OrganizacionesService _organizaciones;
    public ReportesController(ImpactoService impacto,OrganizacionesService organizaciones)
    { _impacto=impacto;_organizaciones=organizaciones; }

    [Authorize(Roles="Administrador"), HttpGet] public IActionResult Index(int? id) { ViewData["Title"]="Reportes ambientales"; return View(); }

    // Solo el administrador descarga reportes generales. Una cooperativa obtiene únicamente
    // información de su organización activa validada contra su membresía real.
    [Authorize(Roles="Administrador,Cooperativa")]
    [HttpGet]
    public async Task<IActionResult> Descargar(DateTime? desde, DateTime? hasta,
        bool cooperativa=false, int? categoria=null, int? material=null, int? centro=null, int? organizacion=null,
        CancellationToken ct=default)
    {
        int? idCooperativa = null;
        if (User.IsInRole("Cooperativa"))
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var id)) return Forbid();
            idCooperativa = await _organizaciones.CooperativaDelUsuario(id,ct);
            if (idCooperativa is null or 0) return Forbid();
        }
        else if (!User.IsInRole("Administrador")) return Forbid();
        else idCooperativa=organizacion;
        // Nunca se acepta una bandera de URL para ampliar los permisos.
        try
        {
            var data=await _impacto.Resumen(desde,hasta,centro,idCooperativa,ct,categoria,material);
            var titulo=idCooperativa.HasValue?"Reporte de mi cooperativa":"Reporte general de impacto";
            var pdf=PdfInformeService.Crear(data,titulo);
            Response.Headers["Cache-Control"]="no-store";
            return File(pdf,"application/pdf","EcoCircular_Reporte_"+DateTime.UtcNow.ToString("yyyyMMdd")+".pdf");
        }
        catch(ArgumentException e){return BadRequest(new {mensaje=e.Message});}
    }

}
