using System.Data;
using System.Security.Claims;
using Microsoft.Data.SqlClient;
using EcoCircular.Web.Services.Backend;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EcoCircular.Web.Controllers.Api;
[ApiController,Route("api/administracion/supervision"),Authorize(Roles="Administrador")]
public sealed class SupervisionApiController : ControllerBase
{
    private readonly SqlStore _db;
    private readonly AuditoriaService _auditoria;
    public SupervisionApiController(SqlStore db, AuditoriaService auditoria){_db=db;_auditoria=auditoria;}
    [HttpGet("publicaciones")]
    public Task<List<object>> Publicaciones(CancellationToken ct)=>_db.QueryAsync(@"SELECT TOP 500 p.IdPublicacion,p.Titulo,p.Estado,p.TipoOperacion,
       m.Nombre Material,p.Provincia,p.Canton,p.FechaPublicacion,u.Correo Propietario,
       (SELECT COUNT(*) FROM dbo.Ofertas o WHERE o.IdPublicacion=p.IdPublicacion) CantidadOfertas
       FROM dbo.Publicaciones p JOIN dbo.Materiales m ON m.IdMaterial=p.IdMaterial
       JOIN dbo.Usuarios u ON u.IdUsuario=p.IdUsuario ORDER BY p.FechaPublicacion DESC",
      r=>(object)new {idPublicacion=r.GetInt32(0),titulo=r.GetString(1),estado=r.GetString(2),
          tipoOperacion=r.GetString(3),material=r.GetString(4),provincia=r.GetString(5),canton=r.GetString(6),
          fechaPublicacion=r.GetDateTime(7),propietario=r.GetString(8),cantidadOfertas=r.GetInt32(9)},ct:ct);
    // El esquema actual solo admite Cancelada: la moderación impide nuevas ofertas,
    // sin alterar intercambios ya reservados o completados.
    public sealed record ModeracionRequest(string Motivo);
    [HttpPatch("publicaciones/{id:int}/retirar"),ValidateAntiForgeryToken]
    public async Task<IActionResult> RetirarPublicacion(int id,[FromBody] ModeracionRequest request,CancellationToken ct)
    {
        if(id<=0 || string.IsNullOrWhiteSpace(request.Motivo) || request.Motivo.Trim().Length<8 || request.Motivo.Length>500)
            return BadRequest(new{mensaje="Indicá un motivo de entre 8 y 500 caracteres."});
        var resultado=await _db.ExecuteAsync(@"UPDATE dbo.Publicaciones SET Estado='Cancelada',FechaActualizacion=SYSUTCDATETIME() WHERE IdPublicacion=@id AND Estado='Disponible'",
            [SqlStore.P("@id",id)],ct);
        if(resultado!=1)return BadRequest(new{mensaje="Solo es posible retirar publicaciones disponibles. Revisá su estado."});
        var usuario=int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        await _auditoria.RegistrarAsync(usuario,"Publicaciones",id.ToString(),"Editar","Retiro administrativo: "+request.Motivo.Trim());
        return Ok(new{mensaje="Publicación retirada."});
    }
}
