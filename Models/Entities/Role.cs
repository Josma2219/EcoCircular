using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace EcoCircular.Models.Entities;

[Index("Nombre", Name = "UQ__Roles__75E3EFCF76065568", IsUnique = true)]
public partial class Role
{
    [Key]
    public byte IdRol { get; set; }

    [StringLength(40)]
    public string Nombre { get; set; } = null!;

    [StringLength(200)]
    public string? Descripcion { get; set; }

    [InverseProperty("IdRolNavigation")]
    public virtual ICollection<Usuario> Usuarios { get; set; } = new List<Usuario>();
}
