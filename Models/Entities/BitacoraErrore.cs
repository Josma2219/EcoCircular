using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace EcoCircular.Models.Entities;

[Index("Fecha", Name = "IX_BitacoraErrores_Fecha", AllDescending = true)]
public partial class BitacoraErrore
{
    [Key]
    public long IdError { get; set; }

    public int? IdUsuario { get; set; }

    [StringLength(100)]
    public string Modulo { get; set; } = null!;

    [StringLength(1000)]
    public string Mensaje { get; set; } = null!;

    public string? Detalle { get; set; }

    public DateTime Fecha { get; set; }

    [ForeignKey("IdUsuario")]
    [InverseProperty("BitacoraErrores")]
    public virtual Usuario? IdUsuarioNavigation { get; set; }
}
