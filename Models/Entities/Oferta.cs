using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace EcoCircular.Models.Entities;

[Index("IdPublicacion", "Estado", Name = "IX_Ofertas_PublicacionEstado")]
[Index("IdUsuarioOfertante", Name = "IX_Ofertas_Usuario")]
public partial class Oferta
{
    [Key]
    public int IdOferta { get; set; }

    public int IdPublicacion { get; set; }

    public int IdUsuarioOfertante { get; set; }

    [StringLength(1000)]
    public string? Mensaje { get; set; }

    [Column(TypeName = "decimal(12, 3)")]
    public decimal CantidadSolicitada { get; set; }

    [StringLength(15)]
    [Unicode(false)]
    public string Estado { get; set; } = null!;

    [Precision(0)]
    public DateTime FechaOferta { get; set; }

    [Precision(0)]
    public DateTime? FechaRespuesta { get; set; }

    public DateOnly? FechaPropuestaEntrega { get; set; }

    [ForeignKey("IdPublicacion")]
    [InverseProperty("Oferta")]
    public virtual Publicacione IdPublicacionNavigation { get; set; } = null!;

    [ForeignKey("IdUsuarioOfertante")]
    [InverseProperty("Oferta")]
    public virtual Usuario IdUsuarioOfertanteNavigation { get; set; } = null!;

    [InverseProperty("IdOfertaNavigation")]
    public virtual Intercambio? Intercambio { get; set; }
}
