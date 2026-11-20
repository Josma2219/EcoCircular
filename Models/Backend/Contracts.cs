using System.ComponentModel.DataAnnotations;

namespace EcoCircular.Web.Models.Backend;

public sealed class RegistroRequest
{
    [Required, StringLength(80)] public string Nombre { get; set; } = "";
    [Required, StringLength(120)] public string Apellidos { get; set; } = "";
    [Required, EmailAddress, StringLength(254)] public string Correo { get; set; } = "";
    [StringLength(25)] public string? Telefono { get; set; }
    [Required, StringLength(60)] public string Provincia { get; set; } = "";
    [Required, StringLength(80)] public string Canton { get; set; } = "";
    [Required, StringLength(80)] public string Distrito { get; set; } = "";
    [Required] public string Contrasena { get; set; } = "";
}
public sealed class IngresoRequest
{
    [Required, EmailAddress] public string Correo { get; set; } = "";
    [Required] public string Contrasena { get; set; } = "";
}
public sealed class PerfilRequest
{
    [Required, StringLength(80)] public string Nombre { get; set; } = "";
    [Required, StringLength(120)] public string Apellidos { get; set; } = "";
    [StringLength(25)] public string? Telefono { get; set; }
    [Required, StringLength(60)] public string Provincia { get; set; } = "";
    [Required, StringLength(80)] public string Canton { get; set; } = "";
    [Required, StringLength(80)] public string Distrito { get; set; } = "";
}
public sealed class CambioContrasenaRequest
{
    [Required] public string Actual { get; set; } = "";
    [Required] public string Nueva { get; set; } = "";
}
public sealed class UsuarioDto
{
    public int IdUsuario { get; set; }
    public string Nombre { get; set; } = "";
    public string Apellidos { get; set; } = "";
    public string Correo { get; set; } = "";
    public string? Telefono { get; set; }
    public string? Provincia { get; set; }
    public string? Canton { get; set; }
    public string? Distrito { get; set; }
    public string Rol { get; set; } = "";
    public bool Activo { get; set; }
}
public sealed class AdministrarUsuarioRequest
{
    [Required, StringLength(80)] public string Nombre { get; set; } = "";
    [Required, StringLength(120)] public string Apellidos { get; set; } = "";
    [Required, EmailAddress, StringLength(254)] public string Correo { get; set; } = "";
    [Required] public byte? IdRol { get; set; }
    [Required] public bool? Activo { get; set; }
}
public sealed class CategoriaRequest
{
    [Required, StringLength(100)] public string Nombre { get; set; } = "";
    [StringLength(250)] public string? Descripcion { get; set; }
}
public sealed class MaterialRequest
{
    [Range(1, int.MaxValue)] public int IdCategoria { get; set; }
    [Required, StringLength(100)] public string Nombre { get; set; } = "";
    [StringLength(300)] public string? Descripcion { get; set; }
    public bool Reciclable { get; set; } = true;
}
public sealed class UnidadRequest
{
    [Required, StringLength(50)] public string Nombre { get; set; } = "";
    [Required, StringLength(12)] public string Simbolo { get; set; } = "";
    public bool EsMasa { get; set; }
}
public sealed record CategoriaDto(int IdCategoria, string Nombre, string? Descripcion, bool Activa);
public sealed record MaterialDto(int IdMaterial, int IdCategoria, string Categoria, string Nombre, string? Descripcion, bool Reciclable, bool Activo);
public sealed record UnidadDto(byte IdUnidad, string Nombre, string Simbolo, bool EsMasa);
public sealed record OperacionResultado(bool Exito, string Mensaje, int? Id = null)
{
    public static OperacionResultado Ok(string mensaje, int? id = null) => new(true, mensaje, id);
    public static OperacionResultado Error(string mensaje) => new(false, mensaje);
}
