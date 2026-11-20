using Microsoft.Data.SqlClient;
using EcoCircular.Web.Models.Backend;

namespace EcoCircular.Web.Services.Backend;

public sealed class CatalogoService
{
    private readonly SqlStore _db;
    public CatalogoService(SqlStore db) => _db = db;

    public Task<List<CategoriaDto>> CategoriasAsync(bool incluirInactivas = false, CancellationToken ct = default) =>
        _db.QueryAsync("SELECT IdCategoria,Nombre,Descripcion,Activa FROM dbo.CategoriasMaterial " +
            (incluirInactivas ? "" : "WHERE Activa=1 ") + "ORDER BY Nombre", r => new CategoriaDto(
                r.GetInt32(0),r.GetString(1),SqlStore.NullableString(r,2),r.GetBoolean(3)),ct:ct);
    public Task<List<MaterialDto>> MaterialesAsync(bool incluirInactivos = false, CancellationToken ct = default) =>
        _db.QueryAsync(@"SELECT m.IdMaterial,m.IdCategoria,c.Nombre,m.Nombre,m.Descripcion,m.Reciclable,m.Activo
            FROM dbo.Materiales m JOIN dbo.CategoriasMaterial c ON c.IdCategoria=m.IdCategoria " +
            (incluirInactivos ? "" : "WHERE m.Activo=1 AND c.Activa=1 ") + "ORDER BY c.Nombre,m.Nombre",
            r => new MaterialDto(r.GetInt32(0),r.GetInt32(1),r.GetString(2),r.GetString(3),
                SqlStore.NullableString(r,4),r.GetBoolean(5),r.GetBoolean(6)),ct:ct);
    public Task<List<UnidadDto>> UnidadesAsync(CancellationToken ct = default) =>
        _db.QueryAsync("SELECT IdUnidad,Nombre,Simbolo,EsMasa FROM dbo.UnidadesMedida ORDER BY Nombre",
            r=>new UnidadDto(r.GetByte(0),r.GetString(1),r.GetString(2),r.GetBoolean(3)),ct:ct);

    public async Task<OperacionResultado> GuardarCategoriaAsync(int? id,CategoriaRequest r,CancellationToken ct=default)
    {
        try
        {
            if (id is null)
            {
                int? nuevo = await _db.ScalarAsync<int>(@"INSERT dbo.CategoriasMaterial(Nombre,Descripcion,Activa)
                    OUTPUT INSERTED.IdCategoria VALUES(@n,@d,1)",new[] {SqlStore.P("@n",r.Nombre.Trim()),SqlStore.P("@d",r.Descripcion?.Trim())},ct);
                return OperacionResultado.Ok("Categoría creada.",nuevo);
            }
            int filas=await _db.ExecuteAsync(@"UPDATE dbo.CategoriasMaterial
                SET Nombre=@n,Descripcion=@d,FechaActualizacion=SYSUTCDATETIME()
                WHERE IdCategoria=@id",new[] {SqlStore.P("@n",r.Nombre.Trim()),SqlStore.P("@d",r.Descripcion?.Trim()),SqlStore.P("@id",id)},ct);
            return filas>0 ? OperacionResultado.Ok("Categoría actualizada.") : OperacionResultado.Error("Categoría no encontrada.");
        }
        catch(SqlException ex) when(SqlStore.Duplicado(ex)) {return OperacionResultado.Error("Ya existe una categoría con ese nombre.");}
    }
    public async Task<bool> EstadoCategoriaAsync(int id,bool activa,CancellationToken ct=default) =>
        await _db.ExecuteAsync(@"UPDATE dbo.CategoriasMaterial SET Activa=@activa,
            FechaActualizacion=SYSUTCDATETIME() WHERE IdCategoria=@id",
            new[] {SqlStore.P("@activa",activa),SqlStore.P("@id",id)},ct)>0;

    public async Task<OperacionResultado> GuardarMaterialAsync(int? id,MaterialRequest r,CancellationToken ct=default)
    {
        int? categoria=await _db.ScalarAsync<int>(@"SELECT IdCategoria FROM dbo.CategoriasMaterial
            WHERE IdCategoria=@id AND Activa=1",new[] {SqlStore.P("@id",r.IdCategoria)},ct);
        if (!categoria.HasValue) return OperacionResultado.Error("La categoría no existe o está inactiva.");
        try
        {
            if(id is null)
            {
                int? nuevo=await _db.ScalarAsync<int>(@"INSERT dbo.Materiales
                    (IdCategoria,Nombre,Descripcion,Reciclable,Activo)
                    OUTPUT INSERTED.IdMaterial VALUES(@c,@n,@d,@r,1)",new[] {
                    SqlStore.P("@c",r.IdCategoria),SqlStore.P("@n",r.Nombre.Trim()),
                    SqlStore.P("@d",r.Descripcion?.Trim()),SqlStore.P("@r",r.Reciclable)},ct);
                return OperacionResultado.Ok("Material creado.",nuevo);
            }
            int filas=await _db.ExecuteAsync(@"UPDATE dbo.Materiales
                SET IdCategoria=@c,Nombre=@n,Descripcion=@d,Reciclable=@r,FechaActualizacion=SYSUTCDATETIME()
                WHERE IdMaterial=@id",new[] {SqlStore.P("@c",r.IdCategoria),SqlStore.P("@n",r.Nombre.Trim()),
                SqlStore.P("@d",r.Descripcion?.Trim()),SqlStore.P("@r",r.Reciclable),SqlStore.P("@id",id)},ct);
            return filas>0 ? OperacionResultado.Ok("Material actualizado.") : OperacionResultado.Error("Material no encontrado.");
        }
        catch(SqlException ex) when(SqlStore.Duplicado(ex)) {return OperacionResultado.Error("El material ya existe en esa categoría.");}
    }
    public async Task<bool> EstadoMaterialAsync(int id,bool activo,CancellationToken ct=default) =>
        await _db.ExecuteAsync(@"UPDATE dbo.Materiales SET Activo=@activo,FechaActualizacion=SYSUTCDATETIME()
            WHERE IdMaterial=@id",new[] {SqlStore.P("@activo",activo),SqlStore.P("@id",id)},ct)>0;

    public async Task<OperacionResultado> GuardarUnidadAsync(byte? id,UnidadRequest r,CancellationToken ct=default)
    {
        try
        {
            if(id is null)
            {
                int? nuevo=await _db.ScalarAsync<int>(@"INSERT dbo.UnidadesMedida(Nombre,Simbolo,EsMasa)
                    OUTPUT INSERTED.IdUnidad VALUES(@n,@s,@m)",new[] {
                    SqlStore.P("@n",r.Nombre.Trim()),SqlStore.P("@s",r.Simbolo.Trim()),SqlStore.P("@m",r.EsMasa)
                },ct);
                return OperacionResultado.Ok("Unidad creada.",nuevo);
            }
            int filas=await _db.ExecuteAsync(@"UPDATE dbo.UnidadesMedida SET Nombre=@n,Simbolo=@s,EsMasa=@m
                WHERE IdUnidad=@id",new[] {SqlStore.P("@n",r.Nombre.Trim()),SqlStore.P("@s",r.Simbolo.Trim()),
                SqlStore.P("@m",r.EsMasa),SqlStore.P("@id",id)},ct);
            return filas>0? OperacionResultado.Ok("Unidad actualizada."):OperacionResultado.Error("Unidad no encontrada.");
        }
        catch(SqlException ex) when(SqlStore.Duplicado(ex)) {return OperacionResultado.Error("Ya existe una unidad con ese nombre o símbolo.");}
    }
}
