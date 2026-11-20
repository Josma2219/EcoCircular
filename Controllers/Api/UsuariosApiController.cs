using System.Security.Claims;
using EcoCircular.Web.Models.Backend;
using EcoCircular.Web.Services.Backend;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcoCircular.Web.Controllers.Api;

[ApiController]
[Route("api/administracion/usuarios")]
[Authorize(Roles="Administrador")]
public sealed class UsuariosApiController : ControllerBase
{
    private readonly UsuarioService _usuarios;
    private readonly AuditoriaService _auditoria;
    public UsuariosApiController(UsuarioService usuarios,AuditoriaService auditoria)
    {
        _usuarios=usuarios;_auditoria=auditoria;
    }
    [HttpGet]
    public Task<List<UsuarioDto>> Listar(CancellationToken ct)=>_usuarios.ListarAsync(ct);
    [HttpPut("{id:int}"),ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(int id,[FromBody] AdministrarUsuarioRequest r,CancellationToken ct)
    {
        if(id<=0) return BadRequest(new {mensaje="Identificador inválido."});
        // Se impide desactivar o degradar la propia cuenta desde este servicio.
        int adminId=int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if(id==adminId)
            return BadRequest(new {mensaje="La modificación de tu propia cuenta administrativa está restringida desde esta operación."});
        var resultado=await _usuarios.AdministrarAsync(id,r,ct);
        if(!resultado.Exito) return BadRequest(new {mensaje=resultado.Mensaje});
        await _auditoria.RegistrarAsync(adminId,"Usuarios",id.ToString(),"Editar","Administración de cuenta/rol/estado");
        return Ok(resultado);
    }
}
