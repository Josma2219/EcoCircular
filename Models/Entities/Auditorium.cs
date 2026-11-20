using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace EcoCircular.Models.Entities;

[Index("IdUsuario", "Fecha", Name = "IX_Auditoria_UsuarioFecha", IsDescending = new[] { false, true })]
public partial class Auditorium
{
    [Key]
    public long IdAuditoria { get; set; }

    public int? IdUsuario { get; set; }

    [StringLength(100)]
    public string TablaAfectada { get; set; } = null!;

    [StringLength(50)]
    public string? IdRegistro { get; set; }

    [StringLength(15)]
    [Unicode(false)]
    public string Accion { get; set; } = null!;

    [StringLength(1000)]
    public string? Detalle { get; set; }

    [Precision(0)]
    public DateTime Fecha { get; set; }

    [ForeignKey("IdUsuario")]
    [InverseProperty("Auditoria")]
    public virtual Usuario? IdUsuarioNavigation { get; set; }
}
