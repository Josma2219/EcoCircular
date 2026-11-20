using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace EcoCircular.Models.Entities;

[Index("IdCategoria", Name = "IX_Materiales_Categoria")]
[Index("IdCategoria", "Nombre", Name = "UQ_Materiales_CategoriaNombre", IsUnique = true)]
public partial class Materiale
{
    [Key]
    public int IdMaterial { get; set; }

    public int IdCategoria { get; set; }

    [StringLength(100)]
    public string Nombre { get; set; } = null!;

    [StringLength(300)]
    public string? Descripcion { get; set; }

    public bool Reciclable { get; set; }

    public bool Activo { get; set; }

    public DateTime FechaRegistro { get; set; }

    public DateTime? FechaActualizacion { get; set; }

    [InverseProperty("IdMaterialNavigation")]
    public virtual ICollection<FactoresImpacto> FactoresImpactos { get; set; } = new List<FactoresImpacto>();

    [ForeignKey("IdCategoria")]
    [InverseProperty("Materiales")]
    public virtual CategoriasMaterial IdCategoriaNavigation { get; set; } = null!;

    [InverseProperty("IdMaterialNavigation")]
    public virtual ICollection<MaterialesAceptadosCentro> MaterialesAceptadosCentros { get; set; } = new List<MaterialesAceptadosCentro>();

    [InverseProperty("IdMaterialNavigation")]
    public virtual ICollection<MaterialesCooperativa> MaterialesCooperativas { get; set; } = new List<MaterialesCooperativa>();

    [InverseProperty("IdMaterialNavigation")]
    public virtual ICollection<MovimientosReciclaje> MovimientosReciclajes { get; set; } = new List<MovimientosReciclaje>();

    [InverseProperty("IdMaterialNavigation")]
    public virtual ICollection<Publicacione> Publicaciones { get; set; } = new List<Publicacione>();

    [InverseProperty("IdMaterialNavigation")]
    public virtual ICollection<SolicitudesRecoleccion> SolicitudesRecoleccions { get; set; } = new List<SolicitudesRecoleccion>();
}
