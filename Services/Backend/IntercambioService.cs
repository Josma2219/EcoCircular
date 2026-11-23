using System.Data;
using EcoCircular.Web.Models.Backend;
using Microsoft.Data.SqlClient;

namespace EcoCircular.Web.Services.Backend;

// Los cambios de varios estados se confirman en una sola transacción SQL.
// La conexión se administra aquí para permitir bloqueos al aceptar/cerrar acuerdos.
public sealed class IntercambioService
{
    private readonly string _cadena;
    private readonly SqlStore _db;
    public IntercambioService(IConfiguration cfg, SqlStore db)
    {
        _cadena=cfg.GetConnectionString("EcoCircularConnection")
            ?? throw new InvalidOperationException("Falta EcoCircularConnection.");
        _db=db;
    }
    private static SqlCommand Cmd(SqlConnection c,SqlTransaction tx,string sql,params SqlParameter[] ps)
    {
        var cmd=new SqlCommand(sql,c,tx);cmd.Parameters.AddRange(ps);return cmd;
    }
    private static async Task<object?> Scalar(SqlConnection c,SqlTransaction tx,string sql,CancellationToken ct,params SqlParameter[] ps)
    {
        using var cmd=Cmd(c,tx,sql,ps);
        var o=await cmd.ExecuteScalarAsync(ct);
        return o is DBNull ? null : o;
    }
    private static async Task<int> Exec(SqlConnection c,SqlTransaction tx,string sql,CancellationToken ct,params SqlParameter[] ps)
    {
        using var cmd=Cmd(c,tx,sql,ps);return await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<OperacionResultado> OfertarAsync(int usuario,OfertaCrearRequest r,CancellationToken ct)
    {
        if(r.CantidadSolicitada<=0 || r.FechaPropuestaEntrega is null)
            return OperacionResultado.Error("Cantidad y fecha propuesta son obligatorias.");
        if(r.FechaPropuestaEntrega.Value.Date<DateTime.UtcNow.Date)
            return OperacionResultado.Error("La fecha propuesta no puede estar en el pasado.");
        await using var c=new SqlConnection(_cadena);await c.OpenAsync(ct);
        using var tx=(SqlTransaction)await c.BeginTransactionAsync(IsolationLevel.ReadCommitted,ct);
        try
        {
            using var check=Cmd(c,tx,@"SELECT IdUsuario,Cantidad,Estado FROM dbo.Publicaciones WITH(UPDLOCK,HOLDLOCK)
                WHERE IdPublicacion=@id",SqlStore.P("@id",r.IdPublicacion));
            await using var reader=await check.ExecuteReaderAsync(ct);
            int propietario;decimal cantidad;string estado;
            if(!await reader.ReadAsync(ct)) {await reader.CloseAsync();await tx.RollbackAsync(ct);return OperacionResultado.Error("Publicación inexistente.");}
            propietario=reader.GetInt32(0);cantidad=reader.GetDecimal(1);estado=reader.GetString(2);
            await reader.CloseAsync();
            if(propietario==usuario || estado!="Disponible" || r.CantidadSolicitada>cantidad)
            {
                await tx.RollbackAsync(ct);
                return OperacionResultado.Error("No podés ofertar sobre esta publicación o la cantidad no está disponible.");
            }
            var id=Convert.ToInt32((await Scalar(c,tx,@"INSERT dbo.Ofertas
                (IdPublicacion,IdUsuarioOfertante,Mensaje,CantidadSolicitada,FechaPropuestaEntrega)
                VALUES(@p,@u,@m,@c,@f); SELECT CONVERT(int,SCOPE_IDENTITY())",ct,
                SqlStore.P("@p",r.IdPublicacion),SqlStore.P("@u",usuario),
                SqlStore.P("@m",r.Mensaje?.Trim()),SqlStore.P("@c",r.CantidadSolicitada),
                SqlStore.P("@f",r.FechaPropuestaEntrega.Value.Date)))!);
            await tx.CommitAsync(ct);
            return OperacionResultado.Ok("Oferta enviada.",id);
        }
        catch {await tx.RollbackAsync(CancellationToken.None);throw;}
    }

    private const string OfertaSelect=@"SELECT o.IdOferta,o.IdPublicacion,p.Titulo,o.IdUsuarioOfertante,
        CONCAT(u.Nombre,' ',u.Apellidos),p.IdUsuario,o.CantidadSolicitada,o.Mensaje,o.Estado,
        o.FechaOferta,o.FechaPropuestaEntrega
        FROM dbo.Ofertas o JOIN dbo.Publicaciones p ON p.IdPublicacion=o.IdPublicacion
        JOIN dbo.Usuarios u ON u.IdUsuario=o.IdUsuarioOfertante";
    private static OfertaDto MapOferta(SqlDataReader r)=>new(r.GetInt32(0),r.GetInt32(1),r.GetString(2),
        r.GetInt32(3),r.GetString(4),r.GetInt32(5),r.GetDecimal(6),SqlStore.NullableString(r,7),
        r.GetString(8),r.GetDateTime(9),r.IsDBNull(10)?null:r.GetDateTime(10));

    public Task<List<OfertaDto>> MisOfertasAsync(int usuario,CancellationToken ct)=>
        _db.QueryAsync(OfertaSelect+@" WHERE o.IdUsuarioOfertante=@u OR p.IdUsuario=@u
          ORDER BY o.FechaOferta DESC",MapOferta,[SqlStore.P("@u",usuario)],ct);

    public async Task<OperacionResultado> RechazarAsync(int id,int propietario,CancellationToken ct)
    {
        var n=await _db.ExecuteAsync(@"UPDATE o SET Estado='Rechazada',FechaRespuesta=SYSUTCDATETIME()
            FROM dbo.Ofertas o JOIN dbo.Publicaciones p ON p.IdPublicacion=o.IdPublicacion
            WHERE o.IdOferta=@id AND p.IdUsuario=@u AND o.Estado='Pendiente'",
            [SqlStore.P("@id",id),SqlStore.P("@u",propietario)],ct);
        return n==1?OperacionResultado.Ok("Oferta rechazada.",id):OperacionResultado.Error("Oferta no disponible para rechazar.");
    }
    public async Task<OperacionResultado> CancelarOfertaAsync(int id,int ofertante,CancellationToken ct)
    {
        var n=await _db.ExecuteAsync(@"UPDATE dbo.Ofertas
            SET Estado='Cancelada',FechaRespuesta=SYSUTCDATETIME()
            WHERE IdOferta=@id AND IdUsuarioOfertante=@u AND Estado='Pendiente'",
            [SqlStore.P("@id",id),SqlStore.P("@u",ofertante)],ct);
        return n==1?OperacionResultado.Ok("Oferta cancelada.",id):OperacionResultado.Error("Oferta no disponible para cancelar.");
    }

    public async Task<OperacionResultado> AceptarAsync(int oferta,int propietario,CancellationToken ct)
    {
        await using var c=new SqlConnection(_cadena);await c.OpenAsync(ct);
        using var tx=(SqlTransaction)await c.BeginTransactionAsync(IsolationLevel.ReadCommitted,ct);
        try
        {
            // Bloqueamos primero la publicación (orden consistente con OfertarAsync).
            var publication=await Scalar(c,tx,@"SELECT IdPublicacion FROM dbo.Ofertas WHERE IdOferta=@o",ct,SqlStore.P("@o",oferta));
            if(publication is null) {await tx.RollbackAsync(ct);return OperacionResultado.Error("Oferta inexistente.");}
            var pub=Convert.ToInt32(publication);
            using var lockCmd=Cmd(c,tx,@"SELECT IdUsuario,Estado,Cantidad FROM dbo.Publicaciones WITH(UPDLOCK,HOLDLOCK)
                WHERE IdPublicacion=@p",SqlStore.P("@p",pub));
            await using var rr=await lockCmd.ExecuteReaderAsync(ct);
            if(!await rr.ReadAsync(ct)){await rr.CloseAsync();await tx.RollbackAsync(ct);return OperacionResultado.Error("Publicación inexistente.");}
            var dueño=rr.GetInt32(0);var estado=rr.GetString(1);var cantidad=rr.GetDecimal(2);
            await rr.CloseAsync();
            if(dueño!=propietario || estado!="Disponible")
            {await tx.RollbackAsync(ct);return OperacionResultado.Error("La publicación no está disponible o no te pertenece.");}
            using var offCmd=Cmd(c,tx,"SELECT Estado,CantidadSolicitada FROM dbo.Ofertas WITH(UPDLOCK,HOLDLOCK) WHERE IdOferta=@o AND IdPublicacion=@p",
                SqlStore.P("@o",oferta),SqlStore.P("@p",pub));
            await using var ofertaReader=await offCmd.ExecuteReaderAsync(ct);
            if(!await ofertaReader.ReadAsync(ct)){await ofertaReader.CloseAsync();await tx.RollbackAsync(ct);return OperacionResultado.Error("Oferta inexistente.");}
            var estadoOferta=ofertaReader.GetString(0);var solicitado=ofertaReader.GetDecimal(1);
            await ofertaReader.CloseAsync();
            if(estadoOferta!="Pendiente" || solicitado>cantidad)
            {await tx.RollbackAsync(ct);return OperacionResultado.Error("Oferta inválida para aceptación.");}
            await Exec(c,tx,"UPDATE dbo.Ofertas SET Estado='Aceptada',FechaRespuesta=SYSUTCDATETIME() WHERE IdOferta=@o",ct,SqlStore.P("@o",oferta));
            await Exec(c,tx,"UPDATE dbo.Publicaciones SET Estado='Reservada',FechaActualizacion=SYSUTCDATETIME() WHERE IdPublicacion=@p",ct,SqlStore.P("@p",pub));
            // Ninguna oferta pendiente debe poder aceptarse después de reservar.
            await Exec(c,tx,@"UPDATE dbo.Ofertas SET Estado='Rechazada',FechaRespuesta=SYSUTCDATETIME()
                WHERE IdPublicacion=@p AND IdOferta<>@o AND Estado='Pendiente'",ct,SqlStore.P("@p",pub),SqlStore.P("@o",oferta));
            var id=Convert.ToInt32((await Scalar(c,tx,@"INSERT dbo.Intercambios(IdOferta)
                OUTPUT INSERTED.IdIntercambio VALUES(@o)",ct,SqlStore.P("@o",oferta)))!);
            await tx.CommitAsync(ct);
            return OperacionResultado.Ok("Oferta aceptada. Intercambio acordado.",id);
        }
        catch {await tx.RollbackAsync(CancellationToken.None);throw;}
    }

    private const string ExchangeSelect=@"SELECT i.IdIntercambio,i.IdOferta,p.IdPublicacion,p.Titulo,
        p.IdUsuario,o.IdUsuarioOfertante,i.Estado,i.FechaAcuerdo,i.FechaEntrega,i.CantidadEntregada
        FROM dbo.Intercambios i JOIN dbo.Ofertas o ON o.IdOferta=i.IdOferta
        JOIN dbo.Publicaciones p ON p.IdPublicacion=o.IdPublicacion";
    private static IntercambioDto MapInter(SqlDataReader r)=>new(r.GetInt32(0),r.GetInt32(1),r.GetInt32(2),
        r.GetString(3),r.GetInt32(4),r.GetInt32(5),r.GetString(6),r.GetDateTime(7),
        r.IsDBNull(8)?null:r.GetDateTime(8),r.IsDBNull(9)?null:r.GetDecimal(9));
    public Task<List<IntercambioDto>> MisIntercambiosAsync(int usuario,CancellationToken ct)=>
        _db.QueryAsync(ExchangeSelect+" WHERE p.IdUsuario=@u OR o.IdUsuarioOfertante=@u ORDER BY i.FechaAcuerdo DESC",
            MapInter,[SqlStore.P("@u",usuario)],ct);

    public async Task<OperacionResultado> CompletarAsync(int intercambio,int usuario,IntercambioCerrarRequest r,CancellationToken ct)
    {
        if(r.FechaEntrega is null || r.CantidadEntregada<=0 || r.PesoKg<=0)
            return OperacionResultado.Error("Fecha, cantidad y peso positivo son obligatorios.");
        if(r.FechaEntrega.Value.Date>DateTime.UtcNow.Date)
            return OperacionResultado.Error("No se puede registrar una entrega futura.");
        await using var c=new SqlConnection(_cadena);await c.OpenAsync(ct);
        using var tx=(SqlTransaction)await c.BeginTransactionAsync(IsolationLevel.ReadCommitted,ct);
        try
        {
            using var cmd=Cmd(c,tx,@"SELECT i.Estado,p.IdUsuario,o.IdUsuarioOfertante,p.IdPublicacion,p.IdMaterial,
                        o.CantidadSolicitada, i.FechaAcuerdo
                    FROM dbo.Intercambios i WITH(UPDLOCK,HOLDLOCK)
                    JOIN dbo.Ofertas o ON o.IdOferta=i.IdOferta
                    JOIN dbo.Publicaciones p ON p.IdPublicacion=o.IdPublicacion
                    WHERE i.IdIntercambio=@i",SqlStore.P("@i",intercambio));
            await using var rd=await cmd.ExecuteReaderAsync(ct);
            if(!await rd.ReadAsync(ct)){await rd.CloseAsync();await tx.RollbackAsync(ct);return OperacionResultado.Error("Intercambio inexistente.");}
            var estado=rd.GetString(0);var propietario=rd.GetInt32(1);var ofertante=rd.GetInt32(2);
            var publicacion=rd.GetInt32(3);var material=rd.GetInt32(4);var cantidad=rd.GetDecimal(5);var acuerdo=rd.GetDateTime(6);
            await rd.CloseAsync();
            // Solo el propietario confirma la entrega. Evitamos confirmaciones cruzadas accidentales.
            if(usuario!=propietario || estado!="Acordado" || r.CantidadEntregada>cantidad ||
                r.FechaEntrega.Value.Date<acuerdo.Date)
            {await tx.RollbackAsync(ct);return OperacionResultado.Error("Solo el propietario puede completar el acuerdo con valores válidos.");}
            var duplicates=await Scalar(c,tx,"SELECT COUNT(1) FROM dbo.MovimientosReciclaje WITH(UPDLOCK,HOLDLOCK) WHERE IdIntercambio=@i",
                ct,SqlStore.P("@i",intercambio));
            if(Convert.ToInt32(duplicates)!=0){await tx.RollbackAsync(ct);return OperacionResultado.Error("El intercambio ya tiene un movimiento registrado.");}
            await Exec(c,tx,@"UPDATE dbo.Intercambios SET Estado='Completado',FechaEntrega=@fecha,
                CantidadEntregada=@cantidad,Observaciones=@obs WHERE IdIntercambio=@i AND Estado='Acordado'",ct,
                SqlStore.P("@fecha",r.FechaEntrega.Value.Date),SqlStore.P("@cantidad",r.CantidadEntregada),
                SqlStore.P("@obs",r.Observaciones?.Trim()),SqlStore.P("@i",intercambio));
            var actualizadas=await Exec(c,tx,"UPDATE dbo.Publicaciones SET Estado='Finalizada',FechaActualizacion=SYSUTCDATETIME() WHERE IdPublicacion=@p AND Estado='Reservada'",ct,SqlStore.P("@p",publicacion));
            if(actualizadas!=1) {await tx.RollbackAsync(ct);return OperacionResultado.Error("La publicación ya no está reservada.");}
            await Exec(c,tx,@"INSERT dbo.MovimientosReciclaje
                (IdMaterial,IdUsuario,IdIntercambio,PesoKg,Origen,FechaMovimiento)
                VALUES(@m,@u,@i,@peso,'Intercambio',@fecha)",ct,
                SqlStore.P("@m",material),SqlStore.P("@u",propietario),SqlStore.P("@i",intercambio),
                SqlStore.P("@peso",r.PesoKg),SqlStore.P("@fecha",r.FechaEntrega.Value.Date));
            await tx.CommitAsync(ct);
            return OperacionResultado.Ok("Intercambio completado; recuperación contabilizada.",intercambio);
        }
        catch {await tx.RollbackAsync(CancellationToken.None);throw;}
    }

    public async Task<OperacionResultado> CancelarIntercambioAsync(int intercambio,int usuario,CancellationToken ct)
    {
        await using var c=new SqlConnection(_cadena);await c.OpenAsync(ct);
        using var tx=(SqlTransaction)await c.BeginTransactionAsync(IsolationLevel.ReadCommitted,ct);
        try
        {
            using var cmd=Cmd(c,tx,@"SELECT i.Estado,p.IdPublicacion,p.IdUsuario,o.IdUsuarioOfertante
                FROM dbo.Intercambios i WITH(UPDLOCK,HOLDLOCK)
                JOIN dbo.Ofertas o ON o.IdOferta=i.IdOferta
                JOIN dbo.Publicaciones p ON p.IdPublicacion=o.IdPublicacion
                WHERE i.IdIntercambio=@i",SqlStore.P("@i",intercambio));
            await using var r=await cmd.ExecuteReaderAsync(ct);
            if(!await r.ReadAsync(ct)){await r.CloseAsync();await tx.RollbackAsync(ct);return OperacionResultado.Error("Intercambio inexistente.");}
            var estado=r.GetString(0);var pub=r.GetInt32(1);var dueño=r.GetInt32(2);var interesado=r.GetInt32(3);
            await r.CloseAsync();
            if(estado!="Acordado" || (usuario!=dueño && usuario!=interesado))
            {await tx.RollbackAsync(ct);return OperacionResultado.Error("No tenés permiso para cancelar el intercambio.");}
            // La oferta aceptada deja de estar vigente cuando se cancela el acuerdo.
            // Las ofertas rechazadas previamente no se reactivan de forma automática.
            var liberada=await Exec(c,tx,"UPDATE dbo.Publicaciones SET Estado='Disponible',FechaActualizacion=SYSUTCDATETIME() WHERE IdPublicacion=@p AND Estado='Reservada'",ct,SqlStore.P("@p",pub));
            if(liberada!=1){await tx.RollbackAsync(ct);return OperacionResultado.Error("La publicación no está reservada; revisá el estado antes de cancelar.");}
            var oferta=await Exec(c,tx,@"UPDATE dbo.Ofertas SET Estado='Cancelada',FechaRespuesta=SYSUTCDATETIME()
               WHERE Estado='Aceptada' AND IdOferta=(SELECT IdOferta FROM dbo.Intercambios WHERE IdIntercambio=@i)",ct,SqlStore.P("@i",intercambio));
            if(oferta!=1){await tx.RollbackAsync(ct);return OperacionResultado.Error("La oferta aceptada no está vigente.");}
            var cambio=await Exec(c,tx,"UPDATE dbo.Intercambios SET Estado='Cancelado' WHERE IdIntercambio=@i AND Estado='Acordado'",ct,SqlStore.P("@i",intercambio));
            if(cambio!=1){await tx.RollbackAsync(ct);return OperacionResultado.Error("El acuerdo ya cambió de estado.");}
            await tx.CommitAsync(ct);
            return OperacionResultado.Ok("Acuerdo cancelado. La publicación vuelve a estar disponible.",intercambio);
        }
        catch {await tx.RollbackAsync(CancellationToken.None);throw;}
    }
}
