using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EcoCircular.Web.Models.Backend;
using EcoCircular.Web.Services.Backend;

namespace EcoCircular.Web.Controllers.Api;

[ApiController]
[Route("api/seguridad")]
public sealed class SeguridadApiController : ControllerBase
{
    private readonly UsuarioService _usuarios;
    private readonly AuditoriaService _auditoria;
    private readonly IAntiforgery _antiforgery;
    public SeguridadApiController(UsuarioService usuarios,AuditoriaService auditoria,IAntiforgery antiforgery)
    {
        _usuarios=usuarios;_auditoria=auditoria;_antiforgery=antiforgery;
    }
    [HttpGet("csrf")]
    [AllowAnonymous]
    public IActionResult Csrf()
    {
        var tokens = _antiforgery.GetAndStoreTokens(HttpContext);
        Response.Headers.CacheControl="no-store";
        return Ok(new {token=tokens.RequestToken});
    }

    [HttpPost("registro"),AllowAnonymous,ValidateAntiForgeryToken]
    public async Task<IActionResult> Registro([FromBody] RegistroRequest r,CancellationToken ct)
    {
        var resultado=await _usuarios.RegistrarAsync(r,ct);
        if(!resultado.Exito) return BadRequest(new {mensaje=resultado.Mensaje});
        await _auditoria.RegistrarAsync(resultado.Id,"Usuarios",resultado.Id?.ToString(),"Crear","Alta de cuenta Ciudadano");
        return StatusCode(201,new {mensaje=resultado.Mensaje,id=resultado.Id});
    }

    [HttpPost("ingresar"),AllowAnonymous,ValidateAntiForgeryToken]
    public async Task<IActionResult> Ingresar([FromBody] IngresoRequest r,CancellationToken ct)
    {
        var cuenta=await _usuarios.AutenticarAsync(r,ct);
        if(cuenta is null)
        {
            if (await _usuarios.CredencialesDeCuentaInactivaAsync(r,ct))
                return StatusCode(403,new {mensaje="Esta cuenta está desactivada. Contactá al administrador para recuperar el acceso."});
            return Unauthorized(new {mensaje="Correo o contraseña incorrectos. Revisá tus datos e intentá nuevamente."});
        }
        var identidad=new ClaimsIdentity(new[] {
            new Claim(ClaimTypes.NameIdentifier,cuenta.IdUsuario.ToString()),
            new Claim(ClaimTypes.Email,cuenta.Correo),
            new Claim(ClaimTypes.Name,cuenta.Correo),
            new Claim(ClaimTypes.Role,cuenta.Rol)
        },CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identidad),new AuthenticationProperties {IsPersistent=false});
        await _auditoria.RegistrarAsync(cuenta.IdUsuario,"Usuarios",cuenta.IdUsuario.ToString(),"Acceder","Inicio de sesión");
        return Ok(new {cuenta.IdUsuario,cuenta.Correo,cuenta.Rol});
    }

    [HttpPost("salir"),Authorize,ValidateAntiForgeryToken]
    public async Task<IActionResult> Salir()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Ok(new {mensaje="Sesión cerrada."});
    }

    private int UsuarioId=>int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    [HttpGet("perfil"),Authorize]
    public async Task<IActionResult> Perfil(CancellationToken ct)
    {
        var perfil=await _usuarios.PerfilAsync(UsuarioId,ct);
        return perfil is null ? NotFound() : Ok(perfil);
    }
    [HttpPut("perfil"),Authorize,ValidateAntiForgeryToken]
    public async Task<IActionResult> EditarPerfil([FromBody] PerfilRequest r,CancellationToken ct)
    {
        bool ok=await _usuarios.ActualizarPerfilAsync(UsuarioId,r,ct);
        if(!ok) return NotFound();
        await _auditoria.RegistrarAsync(UsuarioId,"Usuarios",UsuarioId.ToString(),"Editar","Edición del propio perfil");
        return Ok(new {mensaje="Perfil actualizado."});
    }
    [HttpPut("contrasena"),Authorize,ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarContrasena([FromBody] CambioContrasenaRequest r,CancellationToken ct)
    {
        bool ok=await _usuarios.CambiarContrasenaAsync(UsuarioId,r,ct);
        if(!ok) return BadRequest(new {mensaje="Contraseña actual incorrecta o contraseña nueva inválida (mín. 8 caracteres, letras y números)."});
        await _auditoria.RegistrarAsync(UsuarioId,"Usuarios",UsuarioId.ToString(),"Editar","Cambio de contraseña");
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Ok(new {mensaje="Contraseña actualizada. Volvé a iniciar sesión."});
    }
}
