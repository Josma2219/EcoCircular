using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace EcoCircular.Models.Entities;

[Table("CategoriasMaterial")]
[Index("Nombre", Name = "UQ__Categori__75E3EFCFD8AEA4C2", IsUnique = true)]
public partial class CategoriasMaterial
{
    [Key]
    public int IdCategoria { get; set; }

    [StringLength(100)]
    public string Nombre { get; set; } = null!;

    [StringLength(250)]
    public string? Descripcion { get; set; }

    public bool Activa { get; set; }

    public DateTime FechaRegistro { get; set; }

    public DateTime? FechaActualizacion { get; set; }

    [InverseProperty("IdCategoriaNavigation")]
    public virtual ICollection<Materiale> Materiales { get; set; } = new List<Materiale>();
}
