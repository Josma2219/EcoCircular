using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace EcoCircular.Models.Entities;

[Index("IdOferta", Name = "UQ__Intercam__5420E1DBF9A3125B", IsUnique = true)]
public partial class Intercambio
{
    [Key]
    public int IdIntercambio { get; set; }

    public int IdOferta { get; set; }

    [Precision(0)]
    public DateTime FechaAcuerdo { get; set; }

    [Precision(0)]
    public DateTime? FechaEntrega { get; set; }

    [Column(TypeName = "decimal(12, 3)")]
    public decimal? CantidadEntregada { get; set; }

    [StringLength(15)]
    [Unicode(false)]
    public string Estado { get; set; } = null!;

    [StringLength(600)]
    public string? Observaciones { get; set; }

    [ForeignKey("IdOferta")]
    [InverseProperty("Intercambio")]
    public virtual Oferta IdOfertaNavigation { get; set; } = null!;

    [InverseProperty("IdIntercambioNavigation")]
    public virtual ICollection<MovimientosReciclaje> MovimientosReciclajes { get; set; } = new List<MovimientosReciclaje>();
}
