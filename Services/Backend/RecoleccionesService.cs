using System.Data;
using Microsoft.Data.SqlClient;
using EcoCircular.Web.Models.Backend;
namespace EcoCircular.Web.Services.Backend;
public sealed class RecoleccionesService
{
 private readonly SqlStore _db;private readonly OrganizacionesService _org;private readonly string _cadena;
 public RecoleccionesService(SqlStore db,OrganizacionesService org,IConfiguration cfg){_db=db;_org=org;_cadena=cfg.GetConnectionString("EcoCircularConnection")!;}
 static SqlParameter[] P(params (string,object?)[] a)=>a.Select(x=>SqlStore.P(x.Item1,x.Item2)).ToArray();
 static Dictionary<string,object?> Map(SqlDataReader r){var d=new Dictionary<string,object?>();for(int i=0;i<r.FieldCount;i++){var name=r.GetName(i); var key=char.ToLowerInvariant(name[0])+name.Substring(1);d[key]=r.IsDBNull(i)?null:r.GetValue(i);}return d;}
 public Task<List<Dictionary<string,object?>>> MisSolicitudes(int user,CancellationToken ct)=>_db.QueryAsync(@"SELECT s.*,m.Nombre Material,c.Nombre Centro FROM dbo.SolicitudesRecoleccion s JOIN dbo.Materiales m ON s.IdMaterial=m.IdMaterial JOIN dbo.CentrosAcopio c ON c.IdCentro=s.IdCentro WHERE s.IdUsuario=@u ORDER BY s.FechaCreacion DESC",Map,P(("@u",user)),ct);
 public Task<List<Dictionary<string,object?>>> PendientesCooperativa(int coop,CancellationToken ct)=>_db.QueryAsync(@"SELECT s.*,m.Nombre Material,c.Nombre Centro,u.Nombre+' '+u.Apellidos Solicitante FROM dbo.SolicitudesRecoleccion s JOIN dbo.CentrosAcopio c ON c.IdCentro=s.IdCentro JOIN dbo.Materiales m ON m.IdMaterial=s.IdMaterial JOIN dbo.Usuarios u ON u.IdUsuario=s.IdUsuario WHERE c.IdCooperativa=@co ORDER BY s.FechaCreacion DESC",Map,P(("@co",coop)),ct);
 public async Task<int> Crear(int user,SolicitudGuardar r,CancellationToken ct){
   if(r.CantidadEstimada<=0 || r.IdUnidad<=0 || (r.FechaSolicitada.HasValue && r.FechaSolicitada.Value.Date<DateTime.UtcNow.Date))return 0;
   var valid=await _db.ScalarAsync<int>("SELECT COUNT(*) FROM dbo.CentrosAcopio c JOIN dbo.MaterialesAceptadosCentro a ON a.IdCentro=c.IdCentro JOIN dbo.UnidadesMedida un ON un.IdUnidad=@un WHERE c.Activo=1 AND c.IdCentro=@c AND a.IdMaterial=@m",P(("@c",r.IdCentro),("@m",r.IdMaterial),("@un",r.IdUnidad)),ct);
   if(valid==0)return 0;
   return await _db.ScalarAsync<int>(@"INSERT dbo.SolicitudesRecoleccion(IdUsuario,IdCentro,IdMaterial,IdUnidad,CantidadEstimada,FechaSolicitada,Observaciones) VALUES(@u,@c,@m,@un,@can,@fecha,@obs); SELECT CONVERT(int,SCOPE_IDENTITY())",P(("@u",user),("@c",r.IdCentro),("@m",r.IdMaterial),("@un",r.IdUnidad),("@can",r.CantidadEstimada),("@fecha",r.FechaSolicitada?.Date),("@obs",r.Observaciones)),ct);
 }
 public Task<int> Cancelar(int user,int id,CancellationToken ct)=>_db.ExecuteAsync("UPDATE dbo.SolicitudesRecoleccion SET Estado='Cancelada' WHERE IdSolicitud=@id AND IdUsuario=@u AND Estado='Pendiente'",P(("@u",user),("@id",id)),ct);
 public async Task<int> CambiarEstado(int user,int id,string estado,CancellationToken ct){
    if(estado!="Aceptada" && estado!="Rechazada")return 0;
    return await _db.ExecuteAsync(@"UPDATE s SET Estado=@e FROM dbo.SolicitudesRecoleccion s JOIN dbo.CentrosAcopio c ON c.IdCentro=s.IdCentro JOIN dbo.MiembrosCooperativa m ON m.IdCooperativa=c.IdCooperativa AND m.Activo=1 WHERE m.IdUsuario=@u AND s.IdSolicitud=@id AND s.Estado='Pendiente'",P(("@u",user),("@id",id),("@e",estado)),ct);
 }
 public async Task<bool> Completar(int user,int id,RecoleccionCompletar r,CancellationToken ct){
    if(r.PesoKg<=0)return false;
    await using var c=new SqlConnection(_cadena);await c.OpenAsync(ct);await using var tx=await c.BeginTransactionAsync(IsolationLevel.Serializable,ct);
    try{
       // Primero leemos con bloqueo; UPDATE OUTPUT sin INTO no funciona sobre tablas con triggers.
       int material,centro,solicitante;
       await using(var read=new SqlCommand(@"SELECT s.IdMaterial,s.IdCentro,s.IdUsuario FROM dbo.SolicitudesRecoleccion s WITH(UPDLOCK,HOLDLOCK)
           JOIN dbo.CentrosAcopio ce ON ce.IdCentro=s.IdCentro
           JOIN dbo.MiembrosCooperativa mi ON mi.IdCooperativa=ce.IdCooperativa AND mi.Activo=1
           WHERE mi.IdUsuario=@u AND s.IdSolicitud=@id AND s.Estado='Aceptada'
             AND NOT EXISTS(SELECT 1 FROM dbo.MovimientosReciclaje mv WHERE mv.IdSolicitud=s.IdSolicitud)",c,(SqlTransaction)tx)){
           read.Parameters.AddRange(P(("@u",user),("@id",id)));
           await using var rd=await read.ExecuteReaderAsync(ct);
           if(!await rd.ReadAsync(ct)){await rd.CloseAsync();await tx.RollbackAsync(ct);return false;}
           material=rd.GetInt32(0);centro=rd.GetInt32(1);solicitante=rd.GetInt32(2);
       }
       await using(var update=new SqlCommand("UPDATE dbo.SolicitudesRecoleccion SET Estado='Completada' WHERE IdSolicitud=@id AND Estado='Aceptada'",c,(SqlTransaction)tx)){
           update.Parameters.Add(SqlStore.P("@id",id));
           if(await update.ExecuteNonQueryAsync(ct)!=1){await tx.RollbackAsync(ct);return false;}
       }
       await using(var insert=new SqlCommand("INSERT dbo.MovimientosReciclaje(IdMaterial,IdCentro,IdUsuario,IdSolicitud,PesoKg,Origen,Observaciones) VALUES(@m,@c,@u,@s,@kg,'Recoleccion',@o)",c,(SqlTransaction)tx)){
         insert.Parameters.AddRange(P(("@m",material),("@c",centro),("@u",solicitante),("@s",id),("@kg",r.PesoKg),("@o",r.Observaciones)));await insert.ExecuteNonQueryAsync(ct);}
       await tx.CommitAsync(ct);return true;
    }catch{await tx.RollbackAsync(ct);throw;}
 }
 public async Task<bool> EntregaDirecta(int user,EntregaDirectaGuardar r,CancellationToken ct){
    if(r.PesoKg<=0 || r.Fecha.Date>DateTime.UtcNow.Date || !await _org.PoseeCentro(user,r.IdCentro,ct))return false;
    return await _db.ExecuteAsync(@"INSERT dbo.MovimientosReciclaje(IdMaterial,IdCentro,IdUsuario,PesoKg,Origen,FechaMovimiento,Observaciones) SELECT m.IdMaterial,@c,@u,@kg,'Directo',@f,@o FROM dbo.Materiales m JOIN dbo.MaterialesAceptadosCentro a ON a.IdMaterial=m.IdMaterial WHERE m.IdMaterial=@m AND a.IdCentro=@c",P(("@c",r.IdCentro),("@u",user),("@kg",r.PesoKg),("@f",r.Fecha),("@o",r.Observaciones),("@m",r.IdMaterial)),ct)==1;
 }
}
