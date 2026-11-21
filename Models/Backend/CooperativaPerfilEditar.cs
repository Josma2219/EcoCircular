using System.ComponentModel.DataAnnotations;
namespace EcoCircular.Web.Models.Backend;
public sealed record CooperativaPerfilEditar(
    [Required, EmailAddress, MaxLength(150)] string Correo,
    [MaxLength(40)] string? Telefono,
    [MaxLength(1000)] string? Descripcion,
    [MaxLength(250)] string? Direccion);
