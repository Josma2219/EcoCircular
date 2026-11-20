using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace EcoCircular.Models.Entities;

[PrimaryKey("IdCooperativa", "IdMaterial")]
[Table("MaterialesCooperativa")]
[Index("IdMaterial", Name = "IX_MatCoop_Material")]
public partial class MaterialesCooperativa
{
    [Key]
    public int IdCooperativa { get; set; }

    [Key]
    public int IdMaterial { get; set; }

    [StringLength(250)]
    public string? Observaciones { get; set; }

    [ForeignKey("IdCooperativa")]
    [InverseProperty("MaterialesCooperativas")]
    public virtual Cooperativa IdCooperativaNavigation { get; set; } = null!;

    [ForeignKey("IdMaterial")]
    [InverseProperty("MaterialesCooperativas")]
    public virtual Materiale IdMaterialNavigation { get; set; } = null!;
}
