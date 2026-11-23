using EcoCircular.Data;
using EcoCircular.Web.Configuration;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

var cadena = builder.Configuration.GetConnectionString("EcoCircularConnection")
    ?? throw new InvalidOperationException("Falta EcoCircularConnection en appsettings.json.");

// Database First: el contexto sigue siendo el que generaste desde SQL Server.
builder.Services.AddDbContext<EcoCircularContext>(options => options.UseSqlServer(cadena));

// Servicios, autenticación por cookie, autorización y validación antifalsificación.
builder.Services.AddEcoCircularBackend();

// Se conservan las sesiones que habíamos preparado previamente.
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});

var app = builder.Build();
// El reporte PDF usa las fuentes y el logo guardados en wwwroot.
EcoCircular.Web.Services.Backend.PdfInformeService.Configurar(app.Environment.WebRootPath);
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication(); // Debe ir antes de UseAuthorization.
app.UseAuthorization();
app.MapControllers(); // Activa controladores con rutas /api/...
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.Run();
