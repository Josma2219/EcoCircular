using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace EcoCircular.Models.Entities;

[Index("IdRol", Name = "IX_Usuarios_Rol")]
[Index("Correo", Name = "UQ__Usuarios__60695A19B0346163", IsUnique = true)]
public partial class Usuario
{
    [Key]
    public int IdUsuario { get; set; }

    public byte IdRol { get; set; }

    [StringLength(80)]
    public string Nombre { get; set; } = null!;

    [StringLength(120)]
    public string Apellidos { get; set; } = null!;

    [StringLength(254)]
    public string Correo { get; set; } = null!;

    [StringLength(25)]
    public string? Telefono { get; set; }

    [StringLength(255)]
    public string HashContrasena { get; set; } = null!;

    [StringLength(60)]
    public string? Provincia { get; set; }

    [StringLength(80)]
    public string? Canton { get; set; }

    [StringLength(80)]
    public string? Distrito { get; set; }

    [Precision(0)]
    public DateTime FechaRegistro { get; set; }

    public bool Activo { get; set; }

    public DateTime? FechaActualizacion { get; set; }

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<Auditorium> Auditoria { get; set; } = new List<Auditorium>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<BitacoraErrore> BitacoraErrores { get; set; } = new List<BitacoraErrore>();

    [ForeignKey("IdRol")]
    [InverseProperty("Usuarios")]
    public virtual Role IdRolNavigation { get; set; } = null!;

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<MiembrosCooperativa> MiembrosCooperativas { get; set; } = new List<MiembrosCooperativa>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<MovimientosReciclaje> MovimientosReciclajes { get; set; } = new List<MovimientosReciclaje>();

    [InverseProperty("IdUsuarioOfertanteNavigation")]
    public virtual ICollection<Oferta> Oferta { get; set; } = new List<Oferta>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<Publicacione> Publicaciones { get; set; } = new List<Publicacione>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<SolicitudesRecoleccion> SolicitudesRecoleccions { get; set; } = new List<SolicitudesRecoleccion>();
}
