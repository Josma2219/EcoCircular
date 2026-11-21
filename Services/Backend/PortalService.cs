using System.Data;
using Microsoft.Data.SqlClient;

namespace EcoCircular.Web.Services.Backend;

// Consultas limitadas siempre al usuario autenticado, sin datos de demostración.
public sealed class PortalService
{
    private readonly SqlStore _db;
    public PortalService(SqlStore db) => _db = db;
    static object Dict(SqlDataReader r) { var d = new Dictionary<string, object?>(); for(var i=0;i<r.FieldCount;i++){var n=r.GetName(i);d[char.ToLowerInvariant(n[0])+n[1..]]=r.IsDBNull(i)?null:r.GetValue(i);}return d; }
    static SqlParameter P(string n, object? v) => SqlStore.P(n,v);

    public async Task<object> MiResumen(int user, CancellationToken ct)
    {
        const string sql = @"SELECT
          (SELECT COUNT(*) FROM dbo.Publicaciones WHERE IdUsuario=@u AND Estado='Disponible') AS PublicacionesActivas,
          (SELECT COUNT(*) FROM dbo.Publicaciones WHERE IdUsuario=@u) AS PublicacionesTotales,
          (SELECT COUNT(*) FROM dbo.Ofertas o JOIN dbo.Publicaciones p ON p.IdPublicacion=o.IdPublicacion WHERE p.IdUsuario=@u) AS OfertasRecibidas,
          (SELECT COUNT(*) FROM dbo.Ofertas o JOIN dbo.Publicaciones p ON p.IdPublicacion=o.IdPublicacion WHERE p.IdUsuario=@u AND o.Estado='Pendiente') AS OfertasPendientes,
          (SELECT COUNT(*) FROM dbo.Intercambios i JOIN dbo.Ofertas o ON i.IdOferta=o.IdOferta JOIN dbo.Publicaciones p ON p.IdPublicacion=o.IdPublicacion WHERE (p.IdUsuario=@u OR o.IdUsuarioOfertante=@u) AND i.Estado='Completado') AS IntercambiosCompletados,
          (SELECT COUNT(*) FROM dbo.SolicitudesRecoleccion WHERE IdUsuario=@u AND Estado='Aceptada') AS RecoleccionesProgramadas,
          (SELECT COALESCE(SUM(PesoKg),0) FROM dbo.MovimientosReciclaje WHERE IdUsuario=@u AND YEAR(FechaMovimiento)=YEAR(GETDATE())) AS KgAnuales,
          (SELECT COALESCE(SUM(PesoKg),0) FROM dbo.MovimientosReciclaje WHERE IdUsuario=@u AND FechaMovimiento>=DATEFROMPARTS(YEAR(GETDATE()),MONTH(GETDATE()),1) AND FechaMovimiento<DATEADD(month,1,DATEFROMPARTS(YEAR(GETDATE()),MONTH(GETDATE()),1))) AS KgMes";
        var general=await _db.QueryOneAsync(sql,Dict,[P("@u",user)],ct);
        var meses=await _db.QueryAsync(@"SELECT MONTH(FechaMovimiento) Mes,SUM(PesoKg) Kg FROM dbo.MovimientosReciclaje WHERE IdUsuario=@u AND YEAR(FechaMovimiento)=YEAR(GETDATE()) GROUP BY MONTH(FechaMovimiento) ORDER BY Mes",Dict,[P("@u",user)],ct);
        var materiales=await _db.QueryAsync(@"SELECT TOP 6 m.Nombre Material,SUM(mv.PesoKg) Kg FROM dbo.MovimientosReciclaje mv JOIN dbo.Materiales m ON m.IdMaterial=mv.IdMaterial WHERE mv.IdUsuario=@u AND YEAR(mv.FechaMovimiento)=YEAR(GETDATE()) GROUP BY m.Nombre ORDER BY Kg DESC",Dict,[P("@u",user)],ct);
        var publicaciones=await _db.QueryAsync(@"SELECT TOP 5 p.IdPublicacion,p.Titulo,p.TipoOperacion,p.Estado,COUNT(o.IdOferta) Ofertas FROM dbo.Publicaciones p LEFT JOIN dbo.Ofertas o ON o.IdPublicacion=p.IdPublicacion WHERE p.IdUsuario=@u GROUP BY p.IdPublicacion,p.Titulo,p.TipoOperacion,p.Estado ORDER BY p.IdPublicacion DESC",Dict,[P("@u",user)],ct);
        var actividad=await _db.QueryAsync(@"SELECT TOP 8 x.Titulo,x.Fecha,x.Url FROM (
         SELECT 'Oferta: '+p.Titulo+' ('+o.Estado+')' Titulo,o.FechaOferta Fecha,'/Ofertas/Recibidas' Url FROM dbo.Ofertas o JOIN dbo.Publicaciones p ON p.IdPublicacion=o.IdPublicacion WHERE p.IdUsuario=@u
         UNION ALL SELECT 'Recolección: '+s.Estado,s.FechaCreacion,'/Recolecciones/MisSolicitudes' FROM dbo.SolicitudesRecoleccion s WHERE s.IdUsuario=@u
         UNION ALL SELECT 'Material recuperado',m.FechaMovimiento,'/Usuario' FROM dbo.MovimientosReciclaje m WHERE m.IdUsuario=@u
        ) x ORDER BY x.Fecha DESC",Dict,[P("@u",user)],ct);
        return new {general,meses,materiales,publicaciones,actividad};
    }

    // Eventos existentes de la base de datos: no se inventan notificaciones.
    private const string Events = @"SELECT TOP (60)
       CONCAT('EV-',n.IdEvento) Clave,n.Titulo,n.Fecha,n.Url,
       CAST(CASE WHEN l.Clave IS NULL THEN 0 ELSE 1 END AS bit) Leida
       FROM dbo.NotificacionesEventos n
       LEFT JOIN dbo.NotificacionesLeidas l
       ON l.IdUsuario=n.IdUsuario AND l.Clave=CONCAT('EV-',n.IdEvento)
       WHERE n.IdUsuario=@u ORDER BY n.Fecha DESC,n.IdEvento DESC";
    public Task<List<object>> Notificaciones(int user,CancellationToken ct)=>_db.QueryAsync(Events,Dict,[P("@u",user)],ct);
    public async Task<bool> MarcarLeida(int user,string clave,CancellationToken ct)
    {
        if(string.IsNullOrWhiteSpace(clave)||clave.Length>120)return false;
        var events=await Notificaciones(user,ct);
        if(!events.Any(e=>e is Dictionary<string,object?> d && Equals(d["clave"],clave)))return false;
        await _db.ExecuteAsync(@"IF NOT EXISTS (SELECT 1 FROM dbo.NotificacionesLeidas WHERE IdUsuario=@u AND Clave=@c) INSERT INTO dbo.NotificacionesLeidas (IdUsuario,Clave) VALUES (@u,@c)",[P("@u",user),P("@c",clave)],ct);return true;
    }
    public async Task<int> MarcarTodas(int user,CancellationToken ct)
    {
        var events=await Notificaciones(user,ct);var count=0;
        foreach(var e in events){if(e is Dictionary<string,object?> d && d["leida"] is bool seen && !seen && d["clave"] is string c && await MarcarLeida(user,c,ct))count++;}
        return count;
    }
}
