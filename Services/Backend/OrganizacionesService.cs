using System.Data;
using Microsoft.Data.SqlClient;
using EcoCircular.Web.Models.Backend;
namespace EcoCircular.Web.Services.Backend;

public sealed class OrganizacionesService
{
    private readonly SqlStore _db;
    private readonly string _cadena;
    public OrganizacionesService(SqlStore db,IConfiguration config) { _db=db; _cadena=config.GetConnectionString("EcoCircularConnection")!; }
    private static Dictionary<string,object?> Map(SqlDataReader r){var d=new Dictionary<string,object?>(StringComparer.OrdinalIgnoreCase);for(int i=0;i<r.FieldCount;i++){var name=r.GetName(i); var key=char.ToLowerInvariant(name[0])+name.Substring(1);d[key]=r.IsDBNull(i)?null:r.GetValue(i);}return d;}
    private static SqlParameter[] P(params (string name,object? val)[] args)=>args.Select(a=>SqlStore.P(a.name,a.val)).ToArray();
    public Task<List<Dictionary<string,object?>>> Cooperativas(string? provincia,CancellationToken ct)=>_db.QueryAsync(@"SELECT c.*, (SELECT COUNT(*) FROM dbo.CentrosAcopio z WHERE z.IdCooperativa=c.IdCooperativa AND z.Activo=1) AS TotalCentros FROM dbo.Cooperativas c WHERE c.Activa=1 AND (@prov IS NULL OR c.Provincia=@prov) ORDER BY c.Nombre",Map,P(("@prov",provincia)),ct);
    public Task<List<Dictionary<string,object?>>> Centros(string? provincia,int? material,int? coop,CancellationToken ct)=>_db.QueryAsync(@"SELECT c.*,o.Nombre Cooperativa FROM dbo.CentrosAcopio c LEFT JOIN dbo.Cooperativas o ON o.IdCooperativa=c.IdCooperativa WHERE c.Activo=1 AND (@prov IS NULL OR c.Provincia=@prov) AND (@coop IS NULL OR c.IdCooperativa=@coop) AND (@mat IS NULL OR EXISTS(SELECT 1 FROM dbo.MaterialesAceptadosCentro m WHERE m.IdCentro=c.IdCentro AND m.IdMaterial=@mat)) ORDER BY c.Nombre",Map,P(("@prov",provincia),("@coop",coop),("@mat",material)),ct);
    public Task<List<Dictionary<string,object?>>> MaterialesCentro(int id,CancellationToken ct)=>_db.QueryAsync(@"SELECT mc.IdMaterial,m.Nombre,mc.Observaciones FROM dbo.MaterialesAceptadosCentro mc JOIN dbo.Materiales m ON m.IdMaterial=mc.IdMaterial WHERE mc.IdCentro=@id",Map,P(("@id",id)),ct);
    public Task<List<Dictionary<string,object?>>> MaterialesCooperativa(int id,CancellationToken ct)=>_db.QueryAsync(@"SELECT mc.IdMaterial,m.Nombre,mc.Observaciones FROM dbo.MaterialesCooperativa mc JOIN dbo.Materiales m ON m.IdMaterial=mc.IdMaterial WHERE mc.IdCooperativa=@id",Map,P(("@id",id)),ct);
    public Task<List<Dictionary<string,object?>>> Miembros(int id,CancellationToken ct)=>_db.QueryAsync(@"SELECT m.IdMiembro,m.IdUsuario,u.Nombre,u.Apellidos,m.Cargo,m.Activo FROM dbo.MiembrosCooperativa m JOIN dbo.Usuarios u ON u.IdUsuario=m.IdUsuario WHERE m.IdCooperativa=@id ORDER BY m.Activo DESC",Map,P(("@id",id)),ct);
    public async Task<int?> CooperativaDelUsuario(int user,CancellationToken ct)=> await _db.ScalarAsync<int>("SELECT TOP 1 IdCooperativa FROM dbo.MiembrosCooperativa WHERE IdUsuario=@u AND Activo=1 ORDER BY IdMiembro",P(("@u",user)),ct);
    public async Task<bool> PoseeCentro(int user,int centro,CancellationToken ct) => (await _db.ScalarAsync<int>("SELECT COUNT(*) FROM dbo.CentrosAcopio c JOIN dbo.MiembrosCooperativa m ON m.IdCooperativa=c.IdCooperativa AND m.Activo=1 WHERE c.IdCentro=@c AND m.IdUsuario=@u AND c.Activo=1",P(("@c",centro),("@u",user)),ct))>0;
    public async Task<int> GuardarCooperativa(int? id,CooperativaGuardar r,CancellationToken ct){
        var q=P(("@n",r.Nombre.Trim()),("@j",r.CedulaJuridica),("@e",r.Correo),("@t",r.Telefono),("@d",r.Descripcion),("@p",r.Provincia),("@c",r.Canton),("@di",r.Distrito),("@dir",r.Direccion),("@id",id));
        if(id==null)return await _db.ScalarAsync<int>(@"INSERT dbo.Cooperativas(Nombre,CedulaJuridica,Correo,Telefono,Descripcion,Provincia,Canton,Distrito,Direccion) OUTPUT INSERTED.IdCooperativa VALUES(@n,@j,@e,@t,@d,@p,@c,@di,@dir)",q,ct);
        return await _db.ExecuteAsync(@"UPDATE dbo.Cooperativas SET Nombre=@n,CedulaJuridica=@j,Correo=@e,Telefono=@t,Descripcion=@d,Provincia=@p,Canton=@c,Distrito=@di,Direccion=@dir,FechaActualizacion=SYSUTCDATETIME() WHERE IdCooperativa=@id",q,ct)>0?id.Value:0;
    }
    public async Task<int> GuardarCentro(int? id,CentroGuardar r,CancellationToken ct){
        var q=P(("@co",r.IdCooperativa),("@n",r.Nombre.Trim()),("@t",r.Telefono),("@e",r.Correo),("@p",r.Provincia),("@ca",r.Canton),("@di",r.Distrito),("@dir",r.Direccion),("@lat",r.Latitud),("@lon",r.Longitud),("@h",r.Horario),("@id",id));
        if(id==null)return await _db.ScalarAsync<int>(@"INSERT dbo.CentrosAcopio(IdCooperativa,Nombre,Telefono,Correo,Provincia,Canton,Distrito,Direccion,Latitud,Longitud,Horario) OUTPUT INSERTED.IdCentro VALUES(@co,@n,@t,@e,@p,@ca,@di,@dir,@lat,@lon,@h)",q,ct);
        return await _db.ExecuteAsync(@"UPDATE dbo.CentrosAcopio SET IdCooperativa=@co,Nombre=@n,Telefono=@t,Correo=@e,Provincia=@p,Canton=@ca,Distrito=@di,Direccion=@dir,Latitud=@lat,Longitud=@lon,Horario=@h,FechaActualizacion=SYSUTCDATETIME() WHERE IdCentro=@id",q,ct)>0?id.Value:0;
    }
    public async Task<bool> ActualizarCentroDeCooperativa(int user,int centro,string? horario,IReadOnlyCollection<int> materiales,CancellationToken ct){
        if(!await PoseeCentro(user,centro,ct))return false;
        await using var c=new SqlConnection(_cadena); await c.OpenAsync(ct); await using var tx=await c.BeginTransactionAsync(ct);
        try{
            await using(var cmd=new SqlCommand("UPDATE dbo.CentrosAcopio SET Horario=@h,FechaActualizacion=SYSUTCDATETIME() WHERE IdCentro=@id",c,(SqlTransaction)tx)){cmd.Parameters.AddRange(P(("@h",horario),("@id",centro)));await cmd.ExecuteNonQueryAsync(ct);}
            await using(var cmd=new SqlCommand("DELETE FROM dbo.MaterialesAceptadosCentro WHERE IdCentro=@id",c,(SqlTransaction)tx)){cmd.Parameters.AddWithValue("@id",centro);await cmd.ExecuteNonQueryAsync(ct);}
            foreach(var id in materiales.Distinct()){
                await using var cmd=new SqlCommand("INSERT dbo.MaterialesAceptadosCentro(IdCentro,IdMaterial) SELECT @c,IdMaterial FROM dbo.Materiales WHERE IdMaterial=@m AND Activo=1",c,(SqlTransaction)tx);cmd.Parameters.AddRange(P(("@c",centro),("@m",id)));if(await cmd.ExecuteNonQueryAsync(ct)!=1)throw new InvalidOperationException("Material inválido.");}
            await tx.CommitAsync(ct);return true;
        }catch{await tx.RollbackAsync(ct);throw;}
    }
    public async Task<bool> VincularMiembro(MiembroGuardar r,CancellationToken ct)=>await _db.ExecuteAsync(@"IF EXISTS(SELECT 1 FROM dbo.Usuarios u JOIN dbo.Roles ro ON u.IdRol=ro.IdRol WHERE u.IdUsuario=@u AND ro.Nombre='Cooperativa') MERGE dbo.MiembrosCooperativa AS t USING (SELECT @c AS IdCooperativa,@u AS IdUsuario) s ON t.IdCooperativa=s.IdCooperativa AND t.IdUsuario=s.IdUsuario WHEN MATCHED THEN UPDATE SET Activo=1,Cargo=@car WHEN NOT MATCHED THEN INSERT(IdCooperativa,IdUsuario,Cargo) VALUES(@c,@u,@car);",P(("@c",r.IdCooperativa),("@u",r.IdUsuario),("@car",r.Cargo)),ct)>0;
    public Task<int> EstadoCooperativa(int id,bool activo,CancellationToken ct)=>_db.ExecuteAsync("UPDATE dbo.Cooperativas SET Activa=@a,FechaActualizacion=SYSUTCDATETIME() WHERE IdCooperativa=@id",P(("@a",activo),("@id",id)),ct);
    public Task<int> EstadoCentro(int id,bool activo,CancellationToken ct)=>_db.ExecuteAsync("UPDATE dbo.CentrosAcopio SET Activo=@a,FechaActualizacion=SYSUTCDATETIME() WHERE IdCentro=@id",P(("@a",activo),("@id",id)),ct);
    public async Task<bool> AsociarMaterial(int? user,int coop,MaterialVinculo r,bool centro,int? centroId,CancellationToken ct){
       if(user.HasValue){var own=await CooperativaDelUsuario(user.Value,ct);if(own!=coop)return false;}
       string table=centro?"dbo.MaterialesAceptadosCentro":"dbo.MaterialesCooperativa";
       string fk=centro?"IdCentro":"IdCooperativa";int id=centro?centroId??0:coop;
       if(centro && user.HasValue && !await PoseeCentro(user.Value,id,ct))return false;
       return await _db.ExecuteAsync($@"IF NOT EXISTS(SELECT 1 FROM {table} WHERE {fk}=@id AND IdMaterial=@m) INSERT {table}({fk},IdMaterial,Observaciones) SELECT @id,IdMaterial,@o FROM dbo.Materiales WHERE IdMaterial=@m AND Activo=1",P(("@id",id),("@m",r.IdMaterial),("@o",r.Observaciones)),ct)>0;
    }
}
