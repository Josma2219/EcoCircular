using System.ComponentModel.DataAnnotations;
namespace EcoCircular.Web.Models.Backend;
public sealed record CooperativaGuardar(
    [Required, MaxLength(150)] string Nombre, string? CedulaJuridica, string? Correo,
    string? Telefono, string? Descripcion, string? Provincia, string? Canton,
    string? Distrito, string? Direccion);
public sealed record CentroGuardar(
    int? IdCooperativa, [Required, MaxLength(150)] string Nombre, string? Telefono,
    string? Correo,[Required] string Provincia,[Required] string Canton,
    string? Distrito,[Required] string Direccion,decimal Latitud,decimal Longitud,string? Horario);
public sealed record MiembroGuardar(int IdCooperativa,int IdUsuario,string? Cargo);
public sealed record MaterialVinculo(int IdMaterial,string? Observaciones);
public sealed record SolicitudGuardar(int IdCentro,int IdMaterial,byte IdUnidad,decimal CantidadEstimada,DateTime? FechaSolicitada,string? Observaciones);
public sealed record RecoleccionCompletar(decimal PesoKg,string? Observaciones);
public sealed record EntregaDirectaGuardar(int IdCentro,int IdMaterial,decimal PesoKg,DateTime Fecha,string? Observaciones);
public sealed record FactorGuardar(int IdMaterial,decimal KgCO2eEvitadosPorKg,string Fuente,DateTime FechaInicioVigencia,DateTime? FechaFinVigencia);

// El responsable ya debe existir con rol Cooperativa.
public sealed record CooperativaConResponsableGuardar(CooperativaGuardar Cooperativa,int IdResponsable,string? Cargo);
