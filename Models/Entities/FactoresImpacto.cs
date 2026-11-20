using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace EcoCircular.Models.Entities;

[Table("FactoresImpacto")]
[Index("IdMaterial", "FechaInicioVigencia", Name = "IX_Factores_MaterialFechas")]
[Index("IdMaterial", "FechaInicioVigencia", Name = "UQ_Factores_MaterialInicio", IsUnique = true)]
public partial class FactoresImpacto
{
    [Key]
    public int IdFactor { get; set; }

    public int IdMaterial { get; set; }

    [Column("KgCO2eEvitadosPorKg", TypeName = "decimal(12, 5)")]
    public decimal KgCo2eEvitadosPorKg { get; set; }

    [StringLength(400)]
    public string Fuente { get; set; } = null!;

    public DateOnly FechaInicioVigencia { get; set; }

    public DateOnly? FechaFinVigencia { get; set; }

    [ForeignKey("IdMaterial")]
    [InverseProperty("FactoresImpactos")]
    public virtual Materiale IdMaterialNavigation { get; set; } = null!;
}
