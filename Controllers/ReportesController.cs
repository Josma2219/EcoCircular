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

    [HttpGet] public IActionResult Index(int? id) { ViewData["Title"]="Reportes ambientales"; return View(); }

    // El parámetro 'cooperativa' exige autenticación y no acepta ID arbitrarios.
    [HttpGet]
    public async Task<IActionResult> Descargar(DateTime? desde,DateTime? hasta,bool cooperativa=false,CancellationToken ct=default)
    {
        int? idCooperativa=null;
        if(cooperativa)
        {
            if(User.Identity?.IsAuthenticated!=true)return Challenge();
            if(!User.IsInRole("Cooperativa") && !User.IsInRole("Administrador"))return Forbid();
            if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var id))return Forbid();
            idCooperativa=await _organizaciones.CooperativaDelUsuario(id,ct);
            if(idCooperativa is null or 0)return NotFound("No hay cooperativa vinculada.");
        }
        try
        {
            var data=await _impacto.Resumen(desde,hasta,null,idCooperativa,ct);
            var pdf=PdfInformeService.Crear(data,cooperativa?"Reporte de mi cooperativa":"Reporte general de impacto");
            Response.Headers["Cache-Control"]="no-store";
            return File(pdf,"application/pdf","EcoCircular_Reporte_"+DateTime.UtcNow.ToString("yyyyMMdd")+".pdf");
        }
        catch(ArgumentException e){return BadRequest(new {mensaje=e.Message});}
    }
}
