using Microsoft.AspNetCore.Http;
using System.Data;
using Microsoft.Data.SqlClient;
using EcoCircular.Web.Models.Backend;
namespace EcoCircular.Web.Services.Backend;

// Resultado de negocio tipado: una restricción esperada nunca se comunica como excepción 500.
public enum EstadoActualizacionCentro { Actualizado, SinPermiso, RecoleccionesAbiertas, MaterialInvalido }

public sealed class OrganizacionesService
{
    private readonly SqlStore _db;
    private readonly string _cadena;
    private readonly IHttpContextAccessor _http;
    public OrganizacionesService(SqlStore db,IConfiguration config,IHttpContextAccessor http) { _db=db; _http=http; _cadena=config.GetConnectionString("EcoCircularConnection")!; }
    private static Dictionary<string,object?> Map(SqlDataReader r){var d=new Dictionary<string,object?>(StringComparer.OrdinalIgnoreCase);for(int i=0;i<r.FieldCount;i++){var name=r.GetName(i); var key=char.ToLowerInvariant(name[0])+name.Substring(1);d[key]=r.IsDBNull(i)?null:r.GetValue(i);}return d;}
    private static SqlParameter[] P(params (string name,object? val)[] args)=>args.Select(a=>SqlStore.P(a.name,a.val)).ToArray();
    public Task<List<Dictionary<string,object?>>> Cooperativas(string? provincia,CancellationToken ct)=>_db.QueryAsync(@"SELECT c.*, (SELECT COUNT(*) FROM dbo.CentrosAcopio z WHERE z.IdCooperativa=c.IdCooperativa AND z.Activo=1) AS TotalCentros FROM dbo.Cooperativas c WHERE c.Activa=1 AND (@prov IS NULL OR c.Provincia=@prov) ORDER BY c.Nombre",Map,P(("@prov",provincia)),ct);
    public Task<List<Dictionary<string,object?>>> Centros(string? provincia,int? material,int? coop,CancellationToken ct)=>_db.QueryAsync(@"SELECT c.*,o.Nombre Cooperativa FROM dbo.CentrosAcopio c LEFT JOIN dbo.Cooperativas o ON o.IdCooperativa=c.IdCooperativa WHERE c.Activo=1 AND (c.IdCooperativa IS NULL OR o.Activa=1) AND (@prov IS NULL OR c.Provincia=@prov) AND (@coop IS NULL OR c.IdCooperativa=@coop) AND (@mat IS NULL OR EXISTS(SELECT 1 FROM dbo.MaterialesAceptadosCentro m WHERE m.IdCentro=c.IdCentro AND m.IdMaterial=@mat)) ORDER BY c.Nombre",Map,P(("@prov",provincia),("@coop",coop),("@mat",material)),ct);
    // Consultas privadas: incluyen registros deshabilitados para poder reactivarlos.
    public Task<List<Dictionary<string,object?>>> CooperativasAdministracion(CancellationToken ct)=>_db.QueryAsync(@"SELECT c.*, (SELECT COUNT(*) FROM dbo.CentrosAcopio z WHERE z.IdCooperativa=c.IdCooperativa) AS TotalCentros FROM dbo.Cooperativas c ORDER BY c.Nombre",Map,[],ct);
    public Task<List<Dictionary<string,object?>>> CentrosAdministracion(CancellationToken ct)=>_db.QueryAsync(@"SELECT c.*,o.Nombre Cooperativa FROM dbo.CentrosAcopio c LEFT JOIN dbo.Cooperativas o ON o.IdCooperativa=c.IdCooperativa ORDER BY c.Nombre",Map,[],ct);
    public Task<List<Dictionary<string,object?>>> MiOrganizacion(int usuario,CancellationToken ct)=>_db.QueryAsync(@"SELECT c.* FROM dbo.Cooperativas c JOIN dbo.MiembrosCooperativa m ON m.IdCooperativa=c.IdCooperativa AND m.Activo=1 WHERE m.IdUsuario=@u AND c.Activa=1 ORDER BY c.IdCooperativa",Map,P(("@u",usuario)),ct);
    public async Task<bool> ActualizarMiOrganizacion(int usuario,CooperativaPerfilEditar datos,CancellationToken ct)
    {
        var coop=await CooperativaDelUsuario(usuario,ct);
        if(coop is null || string.IsNullOrWhiteSpace(datos.Correo)) return false;
        // No se permite alterar nombre legal, cédula, rol o estado desde este endpoint.
        return await _db.ExecuteAsync(@"UPDATE c SET Correo=@correo,Telefono=@tel,Descripcion=@desc,Direccion=@dir,FechaActualizacion=SYSUTCDATETIME() FROM dbo.Cooperativas c WHERE c.IdCooperativa=@id AND c.Activa=1",P(("@correo",datos.Correo.Trim()),("@tel",datos.Telefono?.Trim()),("@desc",datos.Descripcion?.Trim()),("@dir",datos.Direccion?.Trim()),("@id",coop)),ct)>0;
    }
    public async Task<bool> QuitarMaterial(int? usuario,int cooperativa,int material,CancellationToken ct)
    {
        if(usuario.HasValue && await CooperativaDelUsuario(usuario.Value,ct)!=cooperativa)return false;
        // No desvincular mientras existan recolecciones abiertas de este material en sus centros.
        return await _db.ExecuteAsync(@"DELETE FROM dbo.MaterialesCooperativa
         WHERE IdCooperativa=@co AND IdMaterial=@mat
         AND NOT EXISTS(SELECT 1 FROM dbo.SolicitudesRecoleccion s JOIN dbo.CentrosAcopio ce ON ce.IdCentro=s.IdCentro
                        WHERE ce.IdCooperativa=@co AND s.IdMaterial=@mat AND s.Estado IN ('Pendiente','Aceptada'))",
         P(("@co",cooperativa),("@mat",material)),ct)>0;
    }
    public Task<List<Dictionary<string,object?>>> MaterialesCentro(int id,CancellationToken ct)=>_db.QueryAsync(@"SELECT mc.IdMaterial,m.Nombre,mc.Observaciones FROM dbo.MaterialesAceptadosCentro mc JOIN dbo.Materiales m ON m.IdMaterial=mc.IdMaterial WHERE mc.IdCentro=@id",Map,P(("@id",id)),ct);
    public Task<List<Dictionary<string,object?>>> MaterialesCooperativa(int id,CancellationToken ct)=>_db.QueryAsync(@"SELECT mc.IdMaterial,m.Nombre,mc.Observaciones FROM dbo.MaterialesCooperativa mc JOIN dbo.Materiales m ON m.IdMaterial=mc.IdMaterial WHERE mc.IdCooperativa=@id",Map,P(("@id",id)),ct);
    public Task<List<Dictionary<string,object?>>> Miembros(int id,CancellationToken ct)=>_db.QueryAsync(@"SELECT m.IdMiembro,m.IdUsuario,u.Nombre,u.Apellidos,m.Cargo,m.Activo FROM dbo.MiembrosCooperativa m JOIN dbo.Usuarios u ON u.IdUsuario=m.IdUsuario WHERE m.IdCooperativa=@id ORDER BY m.Activo DESC",Map,P(("@id",id)),ct);
    public async Task<int?> CooperativaDelUsuario(int user,CancellationToken ct)
    {
        // La preferencia en cookie NUNCA concede permisos: siempre validamos la membresía contra SQL Server.
        var cookie=_http.HttpContext?.Request.Cookies["EcoCircular.Coop"];
        if(int.TryParse(cookie,out var selected) && selected>0)
        {
            var allowed=await _db.ScalarAsync<int>(@"SELECT COUNT(*) FROM dbo.MiembrosCooperativa m JOIN dbo.Cooperativas c ON c.IdCooperativa=m.IdCooperativa
                WHERE m.IdUsuario=@u AND m.IdCooperativa=@co AND m.Activo=1 AND c.Activa=1",P(("@u",user),("@co",selected)),ct);
            if(allowed>0)return selected;
        }
        return await _db.ScalarAsync<int>("SELECT TOP 1 IdCooperativa FROM dbo.MiembrosCooperativa WHERE IdUsuario=@u AND Activo=1 AND EXISTS (SELECT 1 FROM dbo.Cooperativas c WHERE c.IdCooperativa=MiembrosCooperativa.IdCooperativa AND c.Activa=1) ORDER BY IdMiembro",P(("@u",user)),ct);
    }

    public async Task<bool> PoseeCentro(int user,int centro,CancellationToken ct) => (await _db.ScalarAsync<int>("SELECT COUNT(*) FROM dbo.CentrosAcopio c JOIN dbo.MiembrosCooperativa m ON m.IdCooperativa=c.IdCooperativa AND m.Activo=1 WHERE c.IdCentro=@c AND m.IdUsuario=@u AND c.Activo=1",P(("@c",centro),("@u",user)),ct))>0;
    public async Task<int> GuardarCooperativa(int? id,CooperativaGuardar r,CancellationToken ct){
        var q=P(("@n",r.Nombre.Trim()),("@j",r.CedulaJuridica),("@e",r.Correo),("@t",r.Telefono),("@d",r.Descripcion),("@p",r.Provincia),("@c",r.Canton),("@di",r.Distrito),("@dir",r.Direccion),("@id",id));
        if(id==null)return await _db.ScalarAsync<int>(@"INSERT dbo.Cooperativas(Nombre,CedulaJuridica,Correo,Telefono,Descripcion,Provincia,Canton,Distrito,Direccion) OUTPUT INSERTED.IdCooperativa VALUES(@n,@j,@e,@t,@d,@p,@c,@di,@dir)",q,ct);
        return await _db.ExecuteAsync(@"UPDATE dbo.Cooperativas SET Nombre=@n,CedulaJuridica=@j,Correo=@e,Telefono=@t,Descripcion=@d,Provincia=@p,Canton=@c,Distrito=@di,Direccion=@dir,FechaActualizacion=SYSUTCDATETIME() WHERE IdCooperativa=@id",q,ct)>0?id.Value:0;
    }
    // Alta atómica: ni la cooperativa ni su responsable quedan a medias.
    public async Task<int> CrearConResponsable(CooperativaGuardar r,int responsable,string? cargo,CancellationToken ct)
    {
        if(responsable<=0 || string.IsNullOrWhiteSpace(r.Nombre))return 0;
        await using var c=new SqlConnection(_cadena);await c.OpenAsync(ct);
        await using var tx=await c.BeginTransactionAsync(IsolationLevel.Serializable,ct);
        try
        {
            await using(var check=new SqlCommand(@"SELECT COUNT(*) FROM dbo.Usuarios u JOIN dbo.Roles ro ON ro.IdRol=u.IdRol WHERE u.IdUsuario=@u AND u.Activo=1 AND ro.Nombre='Cooperativa'",c,(SqlTransaction)tx))
            {
                check.Parameters.AddWithValue("@u",responsable);
                if(Convert.ToInt32(await check.ExecuteScalarAsync(ct))!=1){await tx.RollbackAsync(ct);return 0;}
            }
            int id;
            await using(var cmd=new SqlCommand(@"INSERT dbo.Cooperativas(Nombre,CedulaJuridica,Correo,Telefono,Descripcion,Provincia,Canton,Distrito,Direccion) OUTPUT INSERTED.IdCooperativa VALUES(@n,@j,@e,@t,@d,@p,@ca,@di,@dir)",c,(SqlTransaction)tx))
            {
                cmd.Parameters.AddRange(P(("@n",r.Nombre.Trim()),("@j",r.CedulaJuridica),("@e",r.Correo),("@t",r.Telefono),("@d",r.Descripcion),("@p",r.Provincia),("@ca",r.Canton),("@di",r.Distrito),("@dir",r.Direccion)));
                id=Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
            }
            await using(var cmd=new SqlCommand(@"INSERT dbo.MiembrosCooperativa(IdCooperativa,IdUsuario,Cargo) VALUES(@c,@u,@cargo)",c,(SqlTransaction)tx))
            {
                cmd.Parameters.AddRange(P(("@c",id),("@u",responsable),("@cargo",cargo)));
                await cmd.ExecuteNonQueryAsync(ct);
            }
            await tx.CommitAsync(ct);return id;
        }
        catch{await tx.RollbackAsync(CancellationToken.None);throw;}
    }

    public async Task<int> GuardarCentro(int? id,CentroGuardar r,CancellationToken ct){
        var q=P(("@co",r.IdCooperativa),("@n",r.Nombre.Trim()),("@t",r.Telefono),("@e",r.Correo),("@p",r.Provincia),("@ca",r.Canton),("@di",r.Distrito),("@dir",r.Direccion),("@lat",r.Latitud),("@lon",r.Longitud),("@h",r.Horario),("@id",id));
        if(id==null)return await _db.ScalarAsync<int>(@"INSERT dbo.CentrosAcopio(IdCooperativa,Nombre,Telefono,Correo,Provincia,Canton,Distrito,Direccion,Latitud,Longitud,Horario) OUTPUT INSERTED.IdCentro VALUES(@co,@n,@t,@e,@p,@ca,@di,@dir,@lat,@lon,@h)",q,ct);
        return await _db.ExecuteAsync(@"UPDATE dbo.CentrosAcopio SET IdCooperativa=@co,Nombre=@n,Telefono=@t,Correo=@e,Provincia=@p,Canton=@ca,Distrito=@di,Direccion=@dir,Latitud=@lat,Longitud=@lon,Horario=@h,FechaActualizacion=SYSUTCDATETIME() WHERE IdCentro=@id",q,ct)>0?id.Value:0;
    }
    public async Task<EstadoActualizacionCentro> ActualizarCentroDeCooperativa(int user,int centro,string? horario,IReadOnlyCollection<int> materiales,CancellationToken ct){
        if(!await PoseeCentro(user,centro,ct))return EstadoActualizacionCentro.SinPermiso;
        await using var c=new SqlConnection(_cadena); await c.OpenAsync(ct); await using var tx=await c.BeginTransactionAsync(ct);
        try{
            await using(var cmd=new SqlCommand("UPDATE dbo.CentrosAcopio SET Horario=@h,FechaActualizacion=SYSUTCDATETIME() WHERE IdCentro=@id",c,(SqlTransaction)tx)){cmd.Parameters.AddRange(P(("@h",horario),("@id",centro)));await cmd.ExecuteNonQueryAsync(ct);}
            // No se pueden quitar materiales con solicitudes pendientes o aceptadas.
            foreach(var oldMaterial in await LeerMaterialesCentro(c,(SqlTransaction)tx,centro,ct))
            {
                if(materiales.Contains(oldMaterial))continue;
                await using var check=new SqlCommand(@"SELECT COUNT(*) FROM dbo.SolicitudesRecoleccion WITH(UPDLOCK,HOLDLOCK)
                    WHERE IdCentro=@c AND IdMaterial=@m AND Estado IN ('Pendiente','Aceptada')",c,(SqlTransaction)tx);
                check.Parameters.AddRange(P(("@c",centro),("@m",oldMaterial)));
                if(Convert.ToInt32(await check.ExecuteScalarAsync(ct))>0)
                    { await tx.RollbackAsync(ct); return EstadoActualizacionCentro.RecoleccionesAbiertas; }
            }
            await using(var cmd=new SqlCommand("DELETE FROM dbo.MaterialesAceptadosCentro WHERE IdCentro=@id",c,(SqlTransaction)tx)){cmd.Parameters.AddWithValue("@id",centro);await cmd.ExecuteNonQueryAsync(ct);}
            foreach(var id in materiales.Distinct()){
                await using var cmd=new SqlCommand("INSERT dbo.MaterialesAceptadosCentro(IdCentro,IdMaterial) SELECT @c,IdMaterial FROM dbo.Materiales WHERE IdMaterial=@m AND Activo=1",c,(SqlTransaction)tx);cmd.Parameters.AddRange(P(("@c",centro),("@m",id)));if(await cmd.ExecuteNonQueryAsync(ct)!=1){await tx.RollbackAsync(ct);return EstadoActualizacionCentro.MaterialInvalido;}}
            await tx.CommitAsync(ct);return EstadoActualizacionCentro.Actualizado;
        }catch{await tx.RollbackAsync(CancellationToken.None);throw;}
    }
    private static async Task<List<int>> LeerMaterialesCentro(SqlConnection c,SqlTransaction tx,int centro,CancellationToken ct)
    {
        var list=new List<int>();
        await using var cmd=new SqlCommand("SELECT IdMaterial FROM dbo.MaterialesAceptadosCentro WITH(UPDLOCK,HOLDLOCK) WHERE IdCentro=@id",c,tx);
        cmd.Parameters.AddWithValue("@id",centro);
        await using var r=await cmd.ExecuteReaderAsync(ct);
        while(await r.ReadAsync(ct))list.Add(r.GetInt32(0));
        return list;
    }
    public async Task<bool> VincularMiembro(MiembroGuardar r,CancellationToken ct)=>await _db.ExecuteAsync(@"IF EXISTS(SELECT 1 FROM dbo.Usuarios u JOIN dbo.Roles ro ON u.IdRol=ro.IdRol WHERE u.IdUsuario=@u AND ro.Nombre='Cooperativa') MERGE dbo.MiembrosCooperativa AS t USING (SELECT @c AS IdCooperativa,@u AS IdUsuario) s ON t.IdCooperativa=s.IdCooperativa AND t.IdUsuario=s.IdUsuario WHEN MATCHED THEN UPDATE SET Activo=1,Cargo=@car WHEN NOT MATCHED THEN INSERT(IdCooperativa,IdUsuario,Cargo) VALUES(@c,@u,@car);",P(("@c",r.IdCooperativa),("@u",r.IdUsuario),("@car",r.Cargo)),ct)>0;
    public Task<int> EstadoMiembro(int cooperativa,int miembro,bool activo,CancellationToken ct)=>
       _db.ExecuteAsync(@"UPDATE dbo.MiembrosCooperativa SET Activo=@a WHERE IdCooperativa=@c AND IdMiembro=@m",
       P(("@a",activo),("@c",cooperativa),("@m",miembro)),ct);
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
