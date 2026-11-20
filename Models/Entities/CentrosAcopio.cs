using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace EcoCircular.Models.Entities;

[Table("CentrosAcopio")]
[Index("IdCooperativa", Name = "IX_Centros_Cooperativa")]
[Index("Provincia", "Canton", Name = "IX_Centros_ProvinciaCanton")]
public partial class CentrosAcopio
{
    [Key]
    public int IdCentro { get; set; }

    public int? IdCooperativa { get; set; }

    [StringLength(150)]
    public string Nombre { get; set; } = null!;

    [StringLength(25)]
    public string? Telefono { get; set; }

    [StringLength(254)]
    public string? Correo { get; set; }

    [StringLength(60)]
    public string Provincia { get; set; } = null!;

    [StringLength(80)]
    public string Canton { get; set; } = null!;

    [StringLength(80)]
    public string? Distrito { get; set; }

    [StringLength(300)]
    public string Direccion { get; set; } = null!;

    [Column(TypeName = "decimal(9, 6)")]
    public decimal Latitud { get; set; }

    [Column(TypeName = "decimal(9, 6)")]
    public decimal Longitud { get; set; }

    [StringLength(250)]
    public string? Horario { get; set; }

    public bool Activo { get; set; }

    public DateTime FechaRegistro { get; set; }

    public DateTime? FechaActualizacion { get; set; }

    [ForeignKey("IdCooperativa")]
    [InverseProperty("CentrosAcopios")]
    public virtual Cooperativa? IdCooperativaNavigation { get; set; }

    [InverseProperty("IdCentroNavigation")]
    public virtual ICollection<MaterialesAceptadosCentro> MaterialesAceptadosCentros { get; set; } = new List<MaterialesAceptadosCentro>();

    [InverseProperty("IdCentroNavigation")]
    public virtual ICollection<MovimientosReciclaje> MovimientosReciclajes { get; set; } = new List<MovimientosReciclaje>();

    [InverseProperty("IdCentroNavigation")]
    public virtual ICollection<SolicitudesRecoleccion> SolicitudesRecoleccions { get; set; } = new List<SolicitudesRecoleccion>();
}
