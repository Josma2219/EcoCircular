using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace EcoCircular.Models.Entities;

[Index("CedulaJuridica", Name = "UQ__Cooperat__024C516558A7C8D4", IsUnique = true)]
public partial class Cooperativa
{
    [Key]
    public int IdCooperativa { get; set; }

    [StringLength(150)]
    public string Nombre { get; set; } = null!;

    [StringLength(30)]
    public string? CedulaJuridica { get; set; }

    [StringLength(254)]
    public string? Correo { get; set; }

    [StringLength(25)]
    public string? Telefono { get; set; }

    [StringLength(500)]
    public string? Descripcion { get; set; }

    [StringLength(60)]
    public string? Provincia { get; set; }

    [StringLength(80)]
    public string? Canton { get; set; }

    [StringLength(80)]
    public string? Distrito { get; set; }

    [StringLength(300)]
    public string? Direccion { get; set; }

    [Precision(0)]
    public DateTime FechaRegistro { get; set; }

    public bool Activa { get; set; }

    public DateTime? FechaActualizacion { get; set; }

    [InverseProperty("IdCooperativaNavigation")]
    public virtual ICollection<CentrosAcopio> CentrosAcopios { get; set; } = new List<CentrosAcopio>();

    [InverseProperty("IdCooperativaNavigation")]
    public virtual ICollection<MaterialesCooperativa> MaterialesCooperativas { get; set; } = new List<MaterialesCooperativa>();

    [InverseProperty("IdCooperativaNavigation")]
    public virtual ICollection<MiembrosCooperativa> MiembrosCooperativas { get; set; } = new List<MiembrosCooperativa>();
}
