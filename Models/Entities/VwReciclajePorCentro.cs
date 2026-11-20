using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace EcoCircular.Models.Entities;

[Keyless]
public partial class VwReciclajePorCentro
{
    public int IdCentro { get; set; }

    [StringLength(150)]
    public string Centro { get; set; } = null!;

    public long? CantidadMovimientos { get; set; }

    [Column(TypeName = "decimal(38, 3)")]
    public decimal? KgRecuperados { get; set; }
}
