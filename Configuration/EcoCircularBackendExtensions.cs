using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Antiforgery;
using EcoCircular.Web.Services.Backend;

namespace EcoCircular.Web.Configuration;

public static class EcoCircularBackendExtensions
{
    public static IServiceCollection AddEcoCircularBackend(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<SqlStore>();
        services.AddScoped<UsuarioService>();
        services.AddScoped<CatalogoService>();
        services.AddScoped<AuditoriaService>();
        services.AddScoped<PublicacionService>();
        services.AddScoped<IntercambioService>();
        services.AddScoped<ImagenPublicacionService>();
        services.AddScoped<ContactoIntercambioService>();
        services.AddScoped<OrganizacionesService>();
        services.AddScoped<RecoleccionesService>();
        services.AddScoped<ImpactoService>();
        services.AddScoped<PortalService>();
        services.AddAntiforgery(options => { options.HeaderName = "X-CSRF-TOKEN"; });
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = "EcoCircular.Auth";
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.LoginPath = "/Cuenta/Ingresar";
                options.AccessDeniedPath = "/Cuenta/Ingresar";
                options.SlidingExpiration = true;
                options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
                options.Events.OnValidatePrincipal = async ctx =>
                {
                    var idStr = ctx.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                    if (!int.TryParse(idStr, out int id))
                    {
                        ctx.RejectPrincipal(); return;
                    }
                    var usuarios = ctx.HttpContext.RequestServices.GetRequiredService<UsuarioService>();
                    var actual = await usuarios.ObtenerCredencialAsync(id,ctx.HttpContext.RequestAborted);
                    var rolCookie = ctx.Principal?.FindFirstValue(ClaimTypes.Role);
                    if(actual is null || !actual.Activo || actual.Rol != rolCookie)
                        ctx.RejectPrincipal();
                };
                options.Events.OnRedirectToLogin = ctx =>
                {
                    if (ctx.Request.Path.StartsWithSegments("/api"))
                    {
                        ctx.Response.StatusCode=StatusCodes.Status401Unauthorized;
                        return Task.CompletedTask;
                    }
                    ctx.Response.Redirect(ctx.RedirectUri);
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = ctx =>
                {
                    if(ctx.Request.Path.StartsWithSegments("/api"))
                    {
                        ctx.Response.StatusCode=StatusCodes.Status403Forbidden;
                        return Task.CompletedTask;
                    }
                    ctx.Response.Redirect(ctx.RedirectUri);
                    return Task.CompletedTask;
                };
            });
        services.AddAuthorization();
        return services;
    }
}
