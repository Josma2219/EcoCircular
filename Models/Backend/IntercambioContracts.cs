using System.ComponentModel.DataAnnotations;

namespace EcoCircular.Web.Models.Backend;

public sealed class PublicacionGuardarRequest
{
    [Range(1, int.MaxValue)] public int IdMaterial { get; set; }
    [Range(1, 255)] public int IdUnidad { get; set; }
    [Required, StringLength(160)] public string Titulo { get; set; } = "";
    [StringLength(1000)] public string? Descripcion { get; set; }
    [Range(typeof(decimal), "0.001", "999999999.999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] public decimal Cantidad { get; set; }
    [Required] public string TipoOperacion { get; set; } = "";
    [Range(typeof(decimal), "0", "9999999999.99", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] public decimal? PrecioReferencial { get; set; }
    [Required, StringLength(60)] public string Provincia { get; set; } = "";
    [Required, StringLength(80)] public string Canton { get; set; } = "";
    [Required, StringLength(80)] public string Distrito { get; set; } = "";
    [StringLength(300)] public string? DireccionAproximada { get; set; }
    [Required] public string EstadoConservacion { get; set; } = "";
}

public sealed class OfertaCrearRequest
{
    [Range(1, int.MaxValue)] public int IdPublicacion { get; set; }
    [Range(typeof(decimal), "0.001", "999999999.999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] public decimal CantidadSolicitada { get; set; }
    [StringLength(1000)] public string? Mensaje { get; set; }
    [Required] public DateTime? FechaPropuestaEntrega { get; set; }
}

public sealed class IntercambioCerrarRequest
{
    [Range(typeof(decimal), "0.001", "999999999.999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] public decimal CantidadEntregada { get; set; }
    [Range(typeof(decimal), "0.001", "999999999.999", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] public decimal PesoKg { get; set; }
    [Required] public DateTime? FechaEntrega { get; set; }
    [StringLength(600)] public string? Observaciones { get; set; }
}

public sealed record PublicacionDto(int IdPublicacion, int IdUsuario, string Publicador,
    int IdMaterial, string Material, string Categoria, byte IdUnidad, string Unidad,
    string Titulo, string? Descripcion, decimal Cantidad, string TipoOperacion,
    decimal? PrecioReferencial, string Provincia, string Canton, string? Distrito,
    string? DireccionAproximada, string? EstadoConservacion, string Estado,
    DateTime FechaPublicacion, string? ImagenPrincipal);

public sealed record OfertaDto(int IdOferta, int IdPublicacion, string Publicacion,
    int IdUsuarioOfertante, string Ofertante, int IdPropietario, decimal CantidadSolicitada,
    string? Mensaje, string Estado, DateTime FechaOferta, DateTime? FechaPropuestaEntrega);

public sealed record IntercambioDto(int IdIntercambio, int IdOferta, int IdPublicacion,
    string Publicacion, int IdPropietario, int IdOfertante, string Estado,
    DateTime FechaAcuerdo, DateTime? FechaEntrega, decimal? CantidadEntregada);

public sealed record PaginaDto<T>(IReadOnlyList<T> Elementos, int Total, int Pagina, int Tamano);
