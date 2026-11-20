namespace EcoCircular.Web.Models.Backend;

public sealed record ImagenPublicacionDto(int IdImagen, int IdPublicacion, string RutaArchivo,
    bool EsPrincipal, DateTime FechaCarga);

public sealed record ContactoIntercambioDto(int IdOferta, int IdIntercambio,
    int IdUsuario, string Nombre, string Correo, string? Telefono);
