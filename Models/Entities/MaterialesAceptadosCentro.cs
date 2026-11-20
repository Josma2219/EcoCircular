using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace EcoCircular.Models.Entities;

[PrimaryKey("IdCentro", "IdMaterial")]
[Table("MaterialesAceptadosCentro")]
[Index("IdMaterial", Name = "IX_Aceptados_Material")]
public partial class MaterialesAceptadosCentro
{
    [Key]
    public int IdCentro { get; set; }

    [Key]
    public int IdMaterial { get; set; }

    [StringLength(250)]
    public string? Observaciones { get; set; }

    [ForeignKey("IdCentro")]
    [InverseProperty("MaterialesAceptadosCentros")]
    public virtual CentrosAcopio IdCentroNavigation { get; set; } = null!;

    [ForeignKey("IdMaterial")]
    [InverseProperty("MaterialesAceptadosCentros")]
    public virtual Materiale IdMaterialNavigation { get; set; } = null!;
}
