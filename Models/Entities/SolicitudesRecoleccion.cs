using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace EcoCircular.Models.Entities;

[Table("SolicitudesRecoleccion")]
[Index("IdCentro", "Estado", Name = "IX_Solicitudes_CentroEstado")]
[Index("IdMaterial", Name = "IX_Solicitudes_Material")]
[Index("IdUsuario", Name = "IX_Solicitudes_Usuario")]
public partial class SolicitudesRecoleccion
{
    [Key]
    public int IdSolicitud { get; set; }

    public int IdUsuario { get; set; }

    public int IdCentro { get; set; }

    public int IdMaterial { get; set; }

    public byte IdUnidad { get; set; }

    [Column(TypeName = "decimal(12, 3)")]
    public decimal CantidadEstimada { get; set; }

    public DateOnly? FechaSolicitada { get; set; }

    [StringLength(15)]
    [Unicode(false)]
    public string Estado { get; set; } = null!;

    [StringLength(500)]
    public string? Observaciones { get; set; }

    [Precision(0)]
    public DateTime FechaCreacion { get; set; }

    [ForeignKey("IdCentro")]
    [InverseProperty("SolicitudesRecoleccions")]
    public virtual CentrosAcopio IdCentroNavigation { get; set; } = null!;

    [ForeignKey("IdMaterial")]
    [InverseProperty("SolicitudesRecoleccions")]
    public virtual Materiale IdMaterialNavigation { get; set; } = null!;

    [ForeignKey("IdUnidad")]
    [InverseProperty("SolicitudesRecoleccions")]
    public virtual UnidadesMedidum IdUnidadNavigation { get; set; } = null!;

    [ForeignKey("IdUsuario")]
    [InverseProperty("SolicitudesRecoleccions")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;

    [InverseProperty("IdSolicitudNavigation")]
    public virtual ICollection<MovimientosReciclaje> MovimientosReciclajes { get; set; } = new List<MovimientosReciclaje>();
}
