using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace EcoCircular.Models.Entities;

[Table("MovimientosReciclaje")]
[Index("IdCentro", Name = "IX_Movimientos_Centro")]
[Index("FechaMovimiento", "IdMaterial", Name = "IX_Movimientos_FechaMaterial")]
[Index("IdIntercambio", Name = "IX_Movimientos_Intercambio")]
[Index("IdSolicitud", Name = "IX_Movimientos_Solicitud")]
[Index("IdUsuario", Name = "IX_Movimientos_Usuario")]
public partial class MovimientosReciclaje
{
    [Key]
    public long IdMovimiento { get; set; }

    public int IdMaterial { get; set; }

    public int? IdCentro { get; set; }

    public int? IdUsuario { get; set; }

    public int? IdIntercambio { get; set; }

    public int? IdSolicitud { get; set; }

    [Column(TypeName = "decimal(12, 3)")]
    public decimal PesoKg { get; set; }

    [StringLength(15)]
    [Unicode(false)]
    public string Origen { get; set; } = null!;

    [Precision(0)]
    public DateTime FechaMovimiento { get; set; }

    [StringLength(500)]
    public string? Observaciones { get; set; }

    [ForeignKey("IdCentro")]
    [InverseProperty("MovimientosReciclajes")]
    public virtual CentrosAcopio? IdCentroNavigation { get; set; }

    [ForeignKey("IdIntercambio")]
    [InverseProperty("MovimientosReciclajes")]
    public virtual Intercambio? IdIntercambioNavigation { get; set; }

    [ForeignKey("IdMaterial")]
    [InverseProperty("MovimientosReciclajes")]
    public virtual Materiale IdMaterialNavigation { get; set; } = null!;

    [ForeignKey("IdSolicitud")]
    [InverseProperty("MovimientosReciclajes")]
    public virtual SolicitudesRecoleccion? IdSolicitudNavigation { get; set; }

    [ForeignKey("IdUsuario")]
    [InverseProperty("MovimientosReciclajes")]
    public virtual Usuario? IdUsuarioNavigation { get; set; }
}
