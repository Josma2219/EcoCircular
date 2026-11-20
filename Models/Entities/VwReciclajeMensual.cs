using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace EcoCircular.Models.Entities;

[Keyless]
public partial class VwReciclajeMensual
{
    public int? Anio { get; set; }

    public int? Mes { get; set; }

    public int IdMaterial { get; set; }

    [StringLength(100)]
    public string Material { get; set; } = null!;

    [StringLength(100)]
    public string Categoria { get; set; } = null!;

    public long? CantidadMovimientos { get; set; }

    [Column(TypeName = "decimal(38, 3)")]
    public decimal? KgRecuperados { get; set; }
}
