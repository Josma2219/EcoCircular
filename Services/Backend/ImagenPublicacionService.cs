using System.Data;
using EcoCircular.Web.Models.Backend;
using Microsoft.Data.SqlClient;

namespace EcoCircular.Web.Services.Backend;

/// <summary>Gestión de archivos publicados; el directorio permitido es propio de la aplicación.</summary>
public sealed class ImagenPublicacionService
{
    private const long LimiteBytes = 2 * 1024 * 1024;
    private const int MaximoImagenes = 6;
    private readonly string _cadena;
    private readonly string _raiz;
    private readonly SqlStore _db;

    public ImagenPublicacionService(IConfiguration config, IWebHostEnvironment env, SqlStore db)
    {
        _cadena = config.GetConnectionString("EcoCircularConnection")
            ?? throw new InvalidOperationException("Falta EcoCircularConnection.");
        _raiz = Path.Combine(env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot"),
            "uploads", "publicaciones");
        _db = db;
    }

    private static ImagenPublicacionDto Map(SqlDataReader r) => new(
        r.GetInt32(0), r.GetInt32(1), r.GetString(2), r.GetBoolean(3), r.GetDateTime(4));

    public async Task<List<ImagenPublicacionDto>?> ListarAsync(int publicacion, int? usuario, bool admin, CancellationToken ct)
    {
        var permitido = await _db.ScalarAsync<int>(@"
            SELECT COUNT(*) FROM dbo.Publicaciones
            WHERE IdPublicacion=@id AND (Estado='Disponible' OR IdUsuario=@usuario OR @admin=1)",
            [SqlStore.P("@id", publicacion), SqlStore.P("@usuario", usuario), SqlStore.P("@admin", admin)], ct);
        if (permitido == 0) return null;
        return await _db.QueryAsync(@"SELECT IdImagen,IdPublicacion,RutaArchivo,EsPrincipal,FechaCarga
            FROM dbo.ImagenesPublicacion WHERE IdPublicacion=@id
            ORDER BY EsPrincipal DESC, IdImagen", Map, [SqlStore.P("@id", publicacion)], ct);
    }

    // Solo se admiten firmas PNG o JPEG. La extensión aportada por el usuario no se utiliza.
    private static async Task<string?> DetectarTipoAsync(IFormFile archivo, CancellationToken ct)
    {
        if (archivo.Length is <= 0 or > LimiteBytes) return null;
        await using var stream = archivo.OpenReadStream();
        var header = new byte[8];
        var bytes = await stream.ReadAsync(header, ct);
        if (bytes >= 8 && header.AsSpan().SequenceEqual(new byte[] {137,80,78,71,13,10,26,10}))
            return ".png";
        if (bytes >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
            return ".jpg";
        return null;
    }

    public async Task<OperacionResultado> SubirAsync(int publicacion, int usuario, IFormFile archivo, CancellationToken ct)
    {
        if (archivo is null) return OperacionResultado.Error("Seleccioná una imagen.");
        var extension = await DetectarTipoAsync(archivo, ct);
        if (extension is null) return OperacionResultado.Error("Solo se permiten imágenes JPG o PNG de máximo 2 MB.");

        var nombre = Guid.NewGuid().ToString("N") + extension;
        var rutaFinal = Path.Combine(_raiz, nombre);
        var url = "/uploads/publicaciones/" + nombre;
        Directory.CreateDirectory(_raiz);
        bool escrito = false;
        try
        {
            // El nombre es aleatorio y no depende de rutas suministradas por el cliente.
            await using (var destino = new FileStream(rutaFinal, FileMode.CreateNew, FileAccess.Write,
                FileShare.None, 65536, useAsync: true))
            {
                escrito = true;
                await archivo.CopyToAsync(destino, ct);
            }
            await using var conn = new SqlConnection(_cadena);
            await conn.OpenAsync(ct);
            await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(ct);
            try
            {
                // Se bloquea la publicación para evitar cambios concurrentes de propietario/estado/cupo.
                await using var bloqueo = new SqlCommand(@"SELECT COUNT(*) FROM dbo.Publicaciones WITH (UPDLOCK, HOLDLOCK)
                    WHERE IdPublicacion=@id AND IdUsuario=@usuario AND Estado='Disponible'", conn, tx);
                bloqueo.Parameters.AddWithValue("@id", publicacion);
                bloqueo.Parameters.AddWithValue("@usuario", usuario);
                if (Convert.ToInt32(await bloqueo.ExecuteScalarAsync(ct)) == 0)
                {
                    await tx.RollbackAsync(CancellationToken.None);
                    return OperacionResultado.Error("La publicación no es tuya o ya no está disponible.");
                }
                await using var consulta = new SqlCommand(@"SELECT COUNT(*) FROM dbo.ImagenesPublicacion
                    WHERE IdPublicacion=@id", conn, tx);
                consulta.Parameters.AddWithValue("@id", publicacion);
                int total = Convert.ToInt32(await consulta.ExecuteScalarAsync(ct));
                if (total >= MaximoImagenes)
                {
                    await tx.RollbackAsync(CancellationToken.None);
                    return OperacionResultado.Error("La publicación ya tiene seis imágenes.");
                }
                await using var insertar = new SqlCommand(@"INSERT INTO dbo.ImagenesPublicacion
                    (IdPublicacion,RutaArchivo,EsPrincipal) OUTPUT INSERTED.IdImagen
                    VALUES(@id,@ruta,@principal)", conn, tx);
                insertar.Parameters.AddWithValue("@id", publicacion);
                insertar.Parameters.AddWithValue("@ruta", url);
                insertar.Parameters.AddWithValue("@principal", total == 0);
                int id = Convert.ToInt32(await insertar.ExecuteScalarAsync(ct));
                await tx.CommitAsync(ct);
                escrito = false; // el archivo queda registrado de forma permanente
                return OperacionResultado.Ok("Imagen agregada.", id);
            }
            catch
            {
                await tx.RollbackAsync(CancellationToken.None);
                throw;
            }
        }
        finally
        {
            if (escrito && File.Exists(rutaFinal)) File.Delete(rutaFinal);
        }
    }

    public async Task<OperacionResultado> PrincipalAsync(int publicacion, int imagen, int usuario, CancellationToken ct)
    {
        await using var conn = new SqlConnection(_cadena);
        await conn.OpenAsync(ct);
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(ct);
        try
        {
            await using var check = new SqlCommand(@"SELECT COUNT(*) FROM dbo.Publicaciones WITH (UPDLOCK,HOLDLOCK)
                WHERE IdPublicacion=@p AND IdUsuario=@u AND Estado='Disponible'", conn, tx);
            check.Parameters.AddWithValue("@p", publicacion);
            check.Parameters.AddWithValue("@u", usuario);
            if (Convert.ToInt32(await check.ExecuteScalarAsync(ct)) == 0)
            {
                await tx.RollbackAsync(CancellationToken.None);
                return OperacionResultado.Error("No podés modificar esta publicación.");
            }
            await using var existe = new SqlCommand(@"SELECT COUNT(*) FROM dbo.ImagenesPublicacion
                WHERE IdPublicacion=@p AND IdImagen=@i", conn, tx);
            existe.Parameters.AddWithValue("@p", publicacion);
            existe.Parameters.AddWithValue("@i", imagen);
            if (Convert.ToInt32(await existe.ExecuteScalarAsync(ct)) == 0)
            {
                await tx.RollbackAsync(CancellationToken.None);
                return OperacionResultado.Error("Imagen no encontrada.");
            }
            // Dos UPDATE separados: compatible con el índice único filtrado de imagen principal.
            await using (var limpiar = new SqlCommand(@"UPDATE dbo.ImagenesPublicacion SET EsPrincipal=0
                WHERE IdPublicacion=@p AND EsPrincipal=1", conn, tx))
            {
                limpiar.Parameters.AddWithValue("@p", publicacion);
                await limpiar.ExecuteNonQueryAsync(ct);
            }
            await using (var elegir = new SqlCommand(@"UPDATE dbo.ImagenesPublicacion SET EsPrincipal=1
                WHERE IdPublicacion=@p AND IdImagen=@i", conn, tx))
            {
                elegir.Parameters.AddWithValue("@p", publicacion);
                elegir.Parameters.AddWithValue("@i", imagen);
                await elegir.ExecuteNonQueryAsync(ct);
            }
            await tx.CommitAsync(ct);
            return OperacionResultado.Ok("Imagen principal actualizada.", imagen);
        }
        catch { await tx.RollbackAsync(CancellationToken.None); throw; }
    }

    public async Task<OperacionResultado> EliminarAsync(int publicacion, int imagen, int usuario, CancellationToken ct)
    {
        string? ruta = null;
        await using var conn = new SqlConnection(_cadena);
        await conn.OpenAsync(ct);
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(ct);
        try
        {
            await using var check = new SqlCommand(@"SELECT COUNT(*) FROM dbo.Publicaciones WITH (UPDLOCK,HOLDLOCK)
                WHERE IdPublicacion=@p AND IdUsuario=@u AND Estado='Disponible'", conn, tx);
            check.Parameters.AddWithValue("@p", publicacion);
            check.Parameters.AddWithValue("@u", usuario);
            if (Convert.ToInt32(await check.ExecuteScalarAsync(ct)) == 0)
            {
                await tx.RollbackAsync(CancellationToken.None);
                return OperacionResultado.Error("No podés modificar esta publicación.");
            }
            await using var buscar = new SqlCommand(@"SELECT RutaArchivo,EsPrincipal FROM dbo.ImagenesPublicacion
                WHERE IdPublicacion=@p AND IdImagen=@i", conn, tx);
            buscar.Parameters.AddWithValue("@p", publicacion);
            buscar.Parameters.AddWithValue("@i", imagen);
            bool principal;
            await using (var r = await buscar.ExecuteReaderAsync(ct))
            {
                if (!await r.ReadAsync(ct))
                {
                    await r.CloseAsync();
                    await tx.RollbackAsync(CancellationToken.None);
                    return OperacionResultado.Error("Imagen no encontrada.");
                }
                ruta = r.GetString(0);
                principal = r.GetBoolean(1);
            }
            await using (var borrar = new SqlCommand("DELETE dbo.ImagenesPublicacion WHERE IdImagen=@i AND IdPublicacion=@p", conn, tx))
            {
                borrar.Parameters.AddWithValue("@i", imagen);
                borrar.Parameters.AddWithValue("@p", publicacion);
                await borrar.ExecuteNonQueryAsync(ct);
            }
            if (principal)
            {
                await using var reasignar = new SqlCommand(@"UPDATE dbo.ImagenesPublicacion SET EsPrincipal=1
                    WHERE IdImagen=(SELECT TOP(1) IdImagen FROM dbo.ImagenesPublicacion
                    WHERE IdPublicacion=@p ORDER BY IdImagen)", conn, tx);
                reasignar.Parameters.AddWithValue("@p", publicacion);
                await reasignar.ExecuteNonQueryAsync(ct);
            }
            await tx.CommitAsync(ct);
        }
        catch { await tx.RollbackAsync(CancellationToken.None); throw; }

        // Jamás se borra una ruta proporcionada por el usuario o recuperada sin validación.
        if (!string.IsNullOrEmpty(ruta) && ruta.StartsWith("/uploads/publicaciones/", StringComparison.Ordinal))
        {
            var nombre = ruta["/uploads/publicaciones/".Length..];
            if (nombre.Length == 36 && Path.GetFileName(nombre) == nombre &&
                Guid.TryParseExact(nombre[..32], "N", out _) && (nombre.EndsWith(".png") || nombre.EndsWith(".jpg")))
            {
                var archivo = Path.Combine(_raiz, nombre);
                try { if (File.Exists(archivo)) File.Delete(archivo); }
                catch (IOException) { /* Un mantenimiento posterior puede limpiar archivos huérfanos. */ }
                catch (UnauthorizedAccessException) { /* Mantener la BD consistente. */ }
            }
        }
        return OperacionResultado.Ok("Imagen eliminada.", imagen);
    }
}
