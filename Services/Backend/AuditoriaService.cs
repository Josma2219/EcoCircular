using EcoCircular.Web.Models.Backend;

namespace EcoCircular.Web.Services.Backend;

public sealed class AuditoriaService
{
    private readonly SqlStore _db;
    private readonly ILogger<AuditoriaService> _logger;
    public AuditoriaService(SqlStore db,ILogger<AuditoriaService> logger)
    {
        _db=db; _logger=logger;
    }
    public async Task RegistrarAsync(int? idUsuario,string tabla,string? idRegistro,string accion,string detalle)
    {
        try
        {
            await _db.ExecuteAsync(@"INSERT dbo.Auditoria(IdUsuario,TablaAfectada,IdRegistro,Accion,Detalle)
                VALUES(@u,@t,@r,@a,@d)",new[] {SqlStore.P("@u",idUsuario),SqlStore.P("@t",tabla),
                    SqlStore.P("@r",idRegistro),SqlStore.P("@a",accion),SqlStore.P("@d",detalle)});
        }
        catch(Exception ex) { _logger.LogError(ex,"No se pudo guardar auditoría de {Tabla}",tabla); }
    }
}
