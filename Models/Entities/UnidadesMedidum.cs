using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace EcoCircular.Models.Entities;

[Index("Simbolo", Name = "UQ__Unidades__090D9EAC4491715D", IsUnique = true)]
[Index("Nombre", Name = "UQ__Unidades__75E3EFCF7712F00B", IsUnique = true)]
public partial class UnidadesMedidum
{
    [Key]
    public byte IdUnidad { get; set; }

    [StringLength(50)]
    public string Nombre { get; set; } = null!;

    [StringLength(12)]
    public string Simbolo { get; set; } = null!;

    public bool EsMasa { get; set; }

    [InverseProperty("IdUnidadNavigation")]
    public virtual ICollection<Publicacione> Publicaciones { get; set; } = new List<Publicacione>();

    [InverseProperty("IdUnidadNavigation")]
    public virtual ICollection<SolicitudesRecoleccion> SolicitudesRecoleccions { get; set; } = new List<SolicitudesRecoleccion>();
}
