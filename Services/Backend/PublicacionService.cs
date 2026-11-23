using System.Data;
using EcoCircular.Web.Models.Backend;
using Microsoft.Data.SqlClient;

namespace EcoCircular.Web.Services.Backend;

public sealed class PublicacionService
{
    private readonly SqlStore _db;
    public PublicacionService(SqlStore db) => _db = db;

    private const string Proyeccion = @"
        SELECT p.IdPublicacion, p.IdUsuario, CONCAT(u.Nombre, ' ', u.Apellidos) Publicador,
               p.IdMaterial, m.Nombre Material, cm.Nombre Categoria,
               p.IdUnidad, um.Simbolo Unidad, p.Titulo, p.Descripcion, p.Cantidad,
               p.TipoOperacion, p.PrecioReferencial, p.Provincia, p.Canton, p.Distrito,
               p.DireccionAproximada, p.EstadoConservacion, p.Estado, p.FechaPublicacion,
               (SELECT TOP(1) im.RutaArchivo FROM dbo.ImagenesPublicacion im
                WHERE im.IdPublicacion=p.IdPublicacion ORDER BY im.EsPrincipal DESC, im.IdImagen) ImagenPrincipal
        FROM dbo.Publicaciones p
        INNER JOIN dbo.Usuarios u ON u.IdUsuario=p.IdUsuario
        INNER JOIN dbo.Materiales m ON m.IdMaterial=p.IdMaterial
        INNER JOIN dbo.CategoriasMaterial cm ON cm.IdCategoria=m.IdCategoria
        INNER JOIN dbo.UnidadesMedida um ON um.IdUnidad=p.IdUnidad";

    private static PublicacionDto Map(SqlDataReader r) => new(
        r.GetInt32(0), r.GetInt32(1), r.GetString(2), r.GetInt32(3), r.GetString(4),
        r.GetString(5), r.GetByte(6), r.GetString(7), r.GetString(8),
        SqlStore.NullableString(r, 9), r.GetDecimal(10), r.GetString(11),
        r.IsDBNull(12) ? null : r.GetDecimal(12), r.GetString(13), r.GetString(14),
        SqlStore.NullableString(r, 15), SqlStore.NullableString(r, 16),
        SqlStore.NullableString(r, 17), r.GetString(18), r.GetDateTime(19),
        SqlStore.NullableString(r, 20));

    public async Task<PaginaDto<PublicacionDto>> BuscarAsync(int pagina, int tamano, string? texto,
        int? categoria, int? material, string? provincia, string? canton, string? operacion,
        CancellationToken ct)
    {
        pagina = Math.Max(1, pagina);
        tamano = Math.Clamp(tamano, 1, 50);
        texto = string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
        provincia = string.IsNullOrWhiteSpace(provincia) ? null : provincia.Trim();
        canton = string.IsNullOrWhiteSpace(canton) ? null : canton.Trim();
        operacion = string.IsNullOrWhiteSpace(operacion) ? null : operacion.Trim();
        // OFFSET tiene que mantenerse en rango de int para SQL Server.
        var salto = (int)Math.Min((long)(pagina - 1) * tamano, int.MaxValue);
        var where = @" WHERE p.Estado='Disponible' AND m.Activo=1 AND cm.Activa=1
            AND (@texto IS NULL OR p.Titulo COLLATE Latin1_General_100_CI_AI LIKE '%' + @texto + '%' OR p.Descripcion COLLATE Latin1_General_100_CI_AI LIKE '%' + @texto + '%' OR m.Nombre COLLATE Latin1_General_100_CI_AI LIKE '%' + @texto + '%' OR cm.Nombre COLLATE Latin1_General_100_CI_AI LIKE '%' + @texto + '%')
            AND (@categoria IS NULL OR m.IdCategoria=@categoria)
            AND (@material IS NULL OR p.IdMaterial=@material)
            AND (@provincia IS NULL OR p.Provincia=@provincia)
            AND (@canton IS NULL OR p.Canton=@canton)
            AND (@operacion IS NULL OR p.TipoOperacion=@operacion)";
        SqlParameter[] args = [ SqlStore.P("@texto",texto), SqlStore.P("@categoria",categoria),
            SqlStore.P("@material",material), SqlStore.P("@provincia",provincia),
            SqlStore.P("@canton",canton),SqlStore.P("@operacion",operacion),
            SqlStore.P("@salto",salto), SqlStore.P("@tamano",tamano) ];
        var total = await _db.ScalarAsync<int>(@"SELECT COUNT(1) FROM dbo.Publicaciones p
            JOIN dbo.Materiales m ON m.IdMaterial=p.IdMaterial
            JOIN dbo.CategoriasMaterial cm ON cm.IdCategoria=m.IdCategoria"+where,args,ct);
        var items = await _db.QueryAsync(Proyeccion+where+@"
            ORDER BY p.FechaPublicacion DESC, p.IdPublicacion DESC
            OFFSET @salto ROWS FETCH NEXT @tamano ROWS ONLY",Map,args,ct);
        return new PaginaDto<PublicacionDto>(items,total,pagina,tamano);
    }

    public Task<PublicacionDto> DetalleAsync(int id, int? usuario, bool administrador, CancellationToken ct) =>
        _db.QueryOneAsync(Proyeccion+@" WHERE p.IdPublicacion=@id AND
            (p.Estado='Disponible' OR p.IdUsuario=@usuario OR @admin=1)",Map,
            [SqlStore.P("@id",id),SqlStore.P("@usuario",usuario),SqlStore.P("@admin",administrador)],ct);

    public Task<List<PublicacionDto>> MisPublicacionesAsync(int usuario, CancellationToken ct) =>
        _db.QueryAsync(Proyeccion+" WHERE p.IdUsuario=@u ORDER BY p.FechaPublicacion DESC",
            Map,[SqlStore.P("@u",usuario)],ct);

    private async Task<string?> ValidarAsync(PublicacionGuardarRequest r, CancellationToken ct)
    {
        r.Titulo = r.Titulo?.Trim() ?? "";
        if (r.Titulo.Length == 0 || string.IsNullOrWhiteSpace(r.Provincia) ||
            string.IsNullOrWhiteSpace(r.Canton) || string.IsNullOrWhiteSpace(r.Distrito))
            return "Completá los campos obligatorios.";
        if (r.Cantidad <= 0) return "La cantidad debe ser mayor que cero.";
        if (r.TipoOperacion is not ("Donacion" or "Venta" or "Intercambio")) return "Tipo de operación inválido.";
        if (r.EstadoConservacion is not ("Nuevo" or "Buen estado" or "Usado" or "Requiere limpieza"))
            return "Estado de conservación inválido.";
        if (r.TipoOperacion != "Venta" && r.PrecioReferencial is not null)
            return "El precio referencial solo corresponde a una venta.";
        if (r.PrecioReferencial < 0) return "El precio no puede ser negativo.";
        var encontrados = await _db.ScalarAsync<int>(@"SELECT COUNT(1)
            FROM dbo.Materiales m JOIN dbo.CategoriasMaterial c ON c.IdCategoria=m.IdCategoria
            WHERE m.IdMaterial=@m AND m.Activo=1 AND c.Activa=1",[SqlStore.P("@m",r.IdMaterial)],ct);
        if (encontrados == 0) return "El material no existe o está desactivado.";
        var unidad = await _db.ScalarAsync<int>("SELECT COUNT(1) FROM dbo.UnidadesMedida WHERE IdUnidad=@u",
            [SqlStore.P("@u",r.IdUnidad)],ct);
        return unidad == 0 ? "Unidad de medida inválida." : null;
    }

    public async Task<OperacionResultado> CrearAsync(int usuario, PublicacionGuardarRequest r, CancellationToken ct)
    {
        var error = await ValidarAsync(r,ct);
        if(error is not null) return OperacionResultado.Error(error);
        var id = await _db.ScalarAsync<int>(@"INSERT dbo.Publicaciones
            (IdUsuario,IdMaterial,IdUnidad,Titulo,Descripcion,Cantidad,TipoOperacion,
             PrecioReferencial,Provincia,Canton,Distrito,DireccionAproximada,EstadoConservacion)
            VALUES(@usuario,@material,@unidad,@titulo,@descripcion,@cantidad,@operacion,
                   @precio,@provincia,@canton,@distrito,@direccion,@conservacion); SELECT CONVERT(int,SCOPE_IDENTITY())",Param(r,usuario),ct);
        return OperacionResultado.Ok("Publicación creada.",id);
    }

    public async Task<OperacionResultado> EditarAsync(int id, int usuario, PublicacionGuardarRequest r, CancellationToken ct)
    {
        var error = await ValidarAsync(r,ct);
        if(error is not null) return OperacionResultado.Error(error);
        var list=Param(r,usuario).Append(SqlStore.P("@id",id));
        var affected=await _db.ExecuteAsync(@"UPDATE dbo.Publicaciones
            SET IdMaterial=@material,IdUnidad=@unidad,Titulo=@titulo,Descripcion=@descripcion,
                Cantidad=@cantidad,TipoOperacion=@operacion,PrecioReferencial=@precio,
                Provincia=@provincia,Canton=@canton,Distrito=@distrito,
                DireccionAproximada=@direccion,EstadoConservacion=@conservacion,
                FechaActualizacion=SYSUTCDATETIME()
            WHERE IdPublicacion=@id AND IdUsuario=@usuario AND Estado='Disponible'",list,ct);
        return affected==1 ? OperacionResultado.Ok("Publicación actualizada.",id)
            : OperacionResultado.Error("No existe, no es tuya o ya no está disponible.");
    }

    public async Task<OperacionResultado> CancelarAsync(int id,int usuario,CancellationToken ct)
    {
        var filas=await _db.ExecuteAsync(@"UPDATE dbo.Publicaciones
            SET Estado='Cancelada',FechaActualizacion=SYSUTCDATETIME()
            WHERE IdPublicacion=@id AND IdUsuario=@u AND Estado='Disponible'",
            [SqlStore.P("@id",id),SqlStore.P("@u",usuario)],ct);
        return filas==1? OperacionResultado.Ok("Publicación cancelada.",id)
            : OperacionResultado.Error("Solo podés cancelar tus publicaciones disponibles.");
    }

    private static SqlParameter[] Param(PublicacionGuardarRequest r,int usuario) =>
    [SqlStore.P("@usuario",usuario),SqlStore.P("@material",r.IdMaterial),SqlStore.P("@unidad",r.IdUnidad),
     SqlStore.P("@titulo",r.Titulo.Trim()),SqlStore.P("@descripcion",r.Descripcion?.Trim()),
     SqlStore.P("@cantidad",r.Cantidad),SqlStore.P("@operacion",r.TipoOperacion),
     SqlStore.P("@precio",r.PrecioReferencial),SqlStore.P("@provincia",r.Provincia.Trim()),
     SqlStore.P("@canton",r.Canton.Trim()),SqlStore.P("@distrito",r.Distrito.Trim()),
     SqlStore.P("@direccion",r.DireccionAproximada?.Trim()),SqlStore.P("@conservacion",r.EstadoConservacion)];
}
