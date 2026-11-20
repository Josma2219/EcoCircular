using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace EcoCircular.Models.Entities;

[Table("MiembrosCooperativa")]
[Index("IdUsuario", Name = "IX_Miembros_Usuario")]
[Index("IdCooperativa", "IdUsuario", Name = "UQ_Miembro_CooperativaUsuario", IsUnique = true)]
public partial class MiembrosCooperativa
{
    [Key]
    public int IdMiembro { get; set; }

    public int IdCooperativa { get; set; }

    public int IdUsuario { get; set; }

    [StringLength(80)]
    public string? Cargo { get; set; }

    public DateOnly FechaIngreso { get; set; }

    public bool Activo { get; set; }

    [ForeignKey("IdCooperativa")]
    [InverseProperty("MiembrosCooperativas")]
    public virtual Cooperativa IdCooperativaNavigation { get; set; } = null!;

    [ForeignKey("IdUsuario")]
    [InverseProperty("MiembrosCooperativas")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
