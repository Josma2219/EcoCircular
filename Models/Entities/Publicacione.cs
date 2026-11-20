using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace EcoCircular.Models.Entities;

[Index("Estado", "FechaPublicacion", Name = "IX_Publicaciones_EstadoFecha", IsDescending = new[] { false, true })]
[Index("IdMaterial", Name = "IX_Publicaciones_Material")]
[Index("IdUsuario", Name = "IX_Publicaciones_Usuario")]
public partial class Publicacione
{
    [Key]
    public int IdPublicacion { get; set; }

    public int IdUsuario { get; set; }

    public int IdMaterial { get; set; }

    public byte IdUnidad { get; set; }

    [StringLength(160)]
    public string Titulo { get; set; } = null!;

    [StringLength(1000)]
    public string? Descripcion { get; set; }

    [Column(TypeName = "decimal(12, 3)")]
    public decimal Cantidad { get; set; }

    [StringLength(15)]
    [Unicode(false)]
    public string TipoOperacion { get; set; } = null!;

    [Column(TypeName = "decimal(12, 2)")]
    public decimal? PrecioReferencial { get; set; }

    [StringLength(60)]
    public string Provincia { get; set; } = null!;

    [StringLength(80)]
    public string Canton { get; set; } = null!;

    [StringLength(300)]
    public string? DireccionAproximada { get; set; }

    [StringLength(15)]
    [Unicode(false)]
    public string Estado { get; set; } = null!;

    [Precision(0)]
    public DateTime FechaPublicacion { get; set; }

    [Precision(0)]
    public DateTime? FechaActualizacion { get; set; }

    [StringLength(80)]
    public string? Distrito { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string? EstadoConservacion { get; set; }

    [ForeignKey("IdMaterial")]
    [InverseProperty("Publicaciones")]
    public virtual Materiale IdMaterialNavigation { get; set; } = null!;

    [ForeignKey("IdUnidad")]
    [InverseProperty("Publicaciones")]
    public virtual UnidadesMedidum IdUnidadNavigation { get; set; } = null!;

    [ForeignKey("IdUsuario")]
    [InverseProperty("Publicaciones")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;

    [InverseProperty("IdPublicacionNavigation")]
    public virtual ImagenesPublicacion? ImagenesPublicacion { get; set; }

    [InverseProperty("IdPublicacionNavigation")]
    public virtual ICollection<Oferta> Oferta { get; set; } = new List<Oferta>();
}
