using EcoCircular.Web.Models.Backend;

namespace EcoCircular.Web.Services.Backend;

public sealed class ContactoIntercambioService
{
    private readonly SqlStore _db;
    public ContactoIntercambioService(SqlStore db) => _db = db;

    /// <summary>Solo las dos partes del acuerdo activo/completado o un administrador pueden ver el contacto.</summary>
    public Task<ContactoIntercambioDto> ConsultarAsync(int oferta, int solicitante, bool administrador,
        CancellationToken ct) => _db.QueryOneAsync(@"
        SELECT o.IdOferta, i.IdIntercambio, otro.IdUsuario,
               CONCAT(otro.Nombre,' ',otro.Apellidos), otro.Correo, otro.Telefono
        FROM dbo.Ofertas o
        JOIN dbo.Publicaciones p ON p.IdPublicacion=o.IdPublicacion
        JOIN dbo.Intercambios i ON i.IdOferta=o.IdOferta
        JOIN dbo.Usuarios otro ON otro.IdUsuario = CASE
             WHEN p.IdUsuario=@solicitante THEN o.IdUsuarioOfertante ELSE p.IdUsuario END
        WHERE o.IdOferta=@oferta
          AND o.Estado='Aceptada' AND i.Estado IN ('Acordado','Completado')
          AND (@admin=1 OR p.IdUsuario=@solicitante OR o.IdUsuarioOfertante=@solicitante)",
        r=>new ContactoIntercambioDto(r.GetInt32(0),r.GetInt32(1),r.GetInt32(2),
            r.GetString(3),r.GetString(4),SqlStore.NullableString(r,5)),
        [SqlStore.P("@oferta",oferta),SqlStore.P("@solicitante",solicitante),SqlStore.P("@admin",administrador)],ct);
}
