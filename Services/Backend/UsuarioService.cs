using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using EcoCircular.Web.Models.Backend;

namespace EcoCircular.Web.Services.Backend;

public sealed class UsuarioService
{
    private readonly SqlStore _db;
    private readonly PasswordHasher<CuentaInterna> _hasher = new();
    public UsuarioService(SqlStore db) => _db = db;
    public sealed class CuentaInterna
    {
        public int IdUsuario { get; set; }
        public string Correo { get; set; } = "";
        public string HashContrasena { get; set; } = "";
        public string Rol { get; set; } = "";
        public bool Activo { get; set; }
    }
    private static CuentaInterna MapCuenta(SqlDataReader r) => new()
    {
        IdUsuario = r.GetInt32(0), Correo = r.GetString(1), HashContrasena = r.GetString(2),
        Rol = r.GetString(3), Activo = r.GetBoolean(4)
    };
    private const string SELECT_CUENTA = @"SELECT u.IdUsuario, u.Correo, u.HashContrasena, r.Nombre, u.Activo
        FROM dbo.Usuarios u INNER JOIN dbo.Roles r ON r.IdRol=u.IdRol";
    private static bool ContraseñaSegura(string clave) => clave.Length >= 8 && clave.Any(char.IsLetter) && clave.Any(char.IsDigit);

    public async Task<OperacionResultado> RegistrarAsync(RegistroRequest request, CancellationToken ct = default)
    {
        if (!ContraseñaSegura(request.Contrasena)) return OperacionResultado.Error("La contraseña debe tener mínimo 8 caracteres, letras y números.");
        string correo = request.Correo.Trim().ToLowerInvariant();
        int? rol = await _db.ScalarAsync<int>("SELECT CONVERT(INT, IdRol) FROM dbo.Roles WHERE Nombre=N'Ciudadano'", ct: ct);
        if (!rol.HasValue) return OperacionResultado.Error("No existe el rol Ciudadano. Aplicá primero el script SQL de la base de datos.");
        var registro = new CuentaInterna { Correo = correo };
        string hash = _hasher.HashPassword(registro, request.Contrasena);
        try
        {
            int? id = await _db.ScalarAsync<int>(@"INSERT dbo.Usuarios
                (IdRol,Nombre,Apellidos,Correo,Telefono,HashContrasena,Provincia,Canton,Distrito,Activo)
                OUTPUT INSERTED.IdUsuario VALUES
                (@rol,@nombre,@apellidos,@correo,@telefono,@hash,@provincia,@canton,@distrito,1)", new[] {
                SqlStore.P("@rol", (byte)rol.Value), SqlStore.P("@nombre",request.Nombre.Trim()),
                SqlStore.P("@apellidos",request.Apellidos.Trim()), SqlStore.P("@correo",correo),
                SqlStore.P("@telefono",request.Telefono?.Trim()),SqlStore.P("@hash",hash),
                SqlStore.P("@provincia",request.Provincia.Trim()),SqlStore.P("@canton",request.Canton.Trim()),
                SqlStore.P("@distrito",request.Distrito.Trim())
            }, ct);
            return OperacionResultado.Ok("Cuenta creada correctamente.",id);
        }
        catch (SqlException ex) when (SqlStore.Duplicado(ex)) { return OperacionResultado.Error("El correo ya está registrado."); }
    }

    public async Task<CuentaInterna?> AutenticarAsync(IngresoRequest request, CancellationToken ct = default)
    {
        var cuenta = await _db.QueryOneAsync(SELECT_CUENTA + " WHERE LOWER(u.Correo)=@correo", MapCuenta,
            new[] { SqlStore.P("@correo",request.Correo.Trim().ToLowerInvariant()) }, ct);
        if (cuenta is null || !cuenta.Activo) return null;
        var validacion = _hasher.VerifyHashedPassword(cuenta, cuenta.HashContrasena, request.Contrasena);
        return validacion == PasswordVerificationResult.Failed ? null : cuenta;
    }
    // Una cuenta desactivada se informa solo si la contraseña corresponde: evita enumerar correos.
    public async Task<bool> CredencialesDeCuentaInactivaAsync(IngresoRequest request, CancellationToken ct = default)
    {
        var cuenta = await _db.QueryOneAsync(SELECT_CUENTA + " WHERE LOWER(u.Correo)=@correo", MapCuenta,
            new[] { SqlStore.P("@correo", request.Correo.Trim().ToLowerInvariant()) }, ct);
        return cuenta is not null && !cuenta.Activo &&
            _hasher.VerifyHashedPassword(cuenta, cuenta.HashContrasena, request.Contrasena) != PasswordVerificationResult.Failed;
    }
    public Task<CuentaInterna?> ObtenerCredencialAsync(int id, CancellationToken ct = default) =>
        _db.QueryOneAsync(SELECT_CUENTA + " WHERE u.IdUsuario=@id", MapCuenta,
            new[] { SqlStore.P("@id",id) }, ct)!;

    private static UsuarioDto MapUsuario(SqlDataReader r) => new()
    {
        IdUsuario=r.GetInt32(0), Nombre=r.GetString(1), Apellidos=r.GetString(2),Correo=r.GetString(3),
        Telefono=SqlStore.NullableString(r,4),Provincia=SqlStore.NullableString(r,5),
        Canton=SqlStore.NullableString(r,6),Distrito=SqlStore.NullableString(r,7),
        Rol=r.GetString(8),Activo=r.GetBoolean(9)
    };
    private const string SELECT_USUARIO = @"SELECT u.IdUsuario,u.Nombre,u.Apellidos,u.Correo,u.Telefono,
        u.Provincia,u.Canton,u.Distrito,r.Nombre,u.Activo
        FROM dbo.Usuarios u INNER JOIN dbo.Roles r ON r.IdRol=u.IdRol";
    public Task<UsuarioDto?> PerfilAsync(int id, CancellationToken ct = default) =>
        _db.QueryOneAsync(SELECT_USUARIO+" WHERE u.IdUsuario=@id",MapUsuario,new[] {SqlStore.P("@id",id)},ct)!;
    public Task<List<UsuarioDto>> ListarAsync(CancellationToken ct = default) =>
        _db.QueryAsync(SELECT_USUARIO+" ORDER BY u.IdUsuario DESC",MapUsuario,ct:ct);

    public async Task<bool> ActualizarPerfilAsync(int id, PerfilRequest r, CancellationToken ct = default)
    {
        int filas = await _db.ExecuteAsync(@"UPDATE dbo.Usuarios SET Nombre=@n,Apellidos=@a,Telefono=@t,
            Provincia=@p,Canton=@c,Distrito=@d,FechaActualizacion=SYSUTCDATETIME()
            WHERE IdUsuario=@id AND Activo=1",new[] {
            SqlStore.P("@n",r.Nombre.Trim()),SqlStore.P("@a",r.Apellidos.Trim()),SqlStore.P("@t",r.Telefono?.Trim()),
            SqlStore.P("@p",r.Provincia.Trim()),SqlStore.P("@c",r.Canton.Trim()),SqlStore.P("@d",r.Distrito.Trim()),SqlStore.P("@id",id)
        },ct);
        return filas > 0;
    }
    public async Task<bool> CambiarContrasenaAsync(int id, CambioContrasenaRequest request, CancellationToken ct = default)
    {
        if (!ContraseñaSegura(request.Nueva)) return false;
        var cuenta = await ObtenerCredencialAsync(id,ct);
        if (cuenta is null || !cuenta.Activo || _hasher.VerifyHashedPassword(cuenta,cuenta.HashContrasena,request.Actual)==PasswordVerificationResult.Failed) return false;
        string hash = _hasher.HashPassword(cuenta,request.Nueva);
        return await _db.ExecuteAsync(@"UPDATE dbo.Usuarios SET HashContrasena=@hash,FechaActualizacion=SYSUTCDATETIME()
            WHERE IdUsuario=@id AND Activo=1",new[] {SqlStore.P("@hash",hash),SqlStore.P("@id",id)},ct)>0;
    }
    public async Task<OperacionResultado> AdministrarAsync(int id, AdministrarUsuarioRequest r, CancellationToken ct = default)
    {
        var rol = await _db.ScalarAsync<int>(
            "SELECT COUNT(1) FROM dbo.Roles WHERE IdRol=@rol",
            new[] { SqlStore.P("@rol", r.IdRol!.Value) }, ct);

        if (rol == 0)
            return OperacionResultado.Error("Rol inválido.");
        try
        {
            int filas = await _db.ExecuteAsync(@"UPDATE dbo.Usuarios SET Nombre=@n,Apellidos=@a,Correo=@correo,IdRol=@rol,
                Activo=@activo,FechaActualizacion=SYSUTCDATETIME() WHERE IdUsuario=@id",new[] {
                    SqlStore.P("@n",r.Nombre.Trim()),SqlStore.P("@a",r.Apellidos.Trim()),
                    SqlStore.P("@correo",r.Correo.Trim().ToLowerInvariant()),SqlStore.P("@rol",r.IdRol.Value),
                    SqlStore.P("@activo",r.Activo!.Value),SqlStore.P("@id",id)
                },ct);
            return filas>0 ? OperacionResultado.Ok("Usuario actualizado.") : OperacionResultado.Error("Usuario no encontrado.");
        }
        catch (SqlException ex) when (SqlStore.Duplicado(ex)) {return OperacionResultado.Error("Ya existe una cuenta con ese correo.");}
    }
}
