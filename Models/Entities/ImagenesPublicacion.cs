using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace EcoCircular.Models.Entities;

[Table("ImagenesPublicacion")]
public partial class ImagenesPublicacion
{
    [Key]
    public int IdImagen { get; set; }

    public int IdPublicacion { get; set; }

    [StringLength(500)]
    public string RutaArchivo { get; set; } = null!;

    public bool EsPrincipal { get; set; }

    [Precision(0)]
    public DateTime FechaCarga { get; set; }

    [ForeignKey("IdPublicacion")]
    [InverseProperty("ImagenesPublicacion")]
    public virtual Publicacione IdPublicacionNavigation { get; set; } = null!;
}
