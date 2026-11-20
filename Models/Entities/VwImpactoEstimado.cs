using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace EcoCircular.Models.Entities;

[Keyless]
public partial class VwImpactoEstimado
{
    public long IdMovimiento { get; set; }

    [Precision(0)]
    public DateTime FechaMovimiento { get; set; }

    [StringLength(100)]
    public string Material { get; set; } = null!;

    [Column(TypeName = "decimal(12, 3)")]
    public decimal PesoKg { get; set; }

    [Column("KgCO2eEvitadosPorKg", TypeName = "decimal(12, 5)")]
    public decimal? KgCo2eEvitadosPorKg { get; set; }

    [Column("KgCO2eEstimados", TypeName = "decimal(20, 5)")]
    public decimal? KgCo2eEstimados { get; set; }

    [StringLength(400)]
    public string? Fuente { get; set; }
}
