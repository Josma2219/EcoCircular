# EcoCircular — estructura inicial ASP.NET Core MVC

## Contenido
Proyecto web con controladores y vistas Razor (`.cshtml`) para ciudadano, visitante, administrador y cooperativa. Diseño base con Bootstrap 5, CSS y JavaScript. Logo incluido. Los ejemplos de listado, indicadores y formularios son **maquetas visuales** y no afirman registrar datos.

## Ejecución
1. Instalar .NET SDK 8.
2. Abrir `EcoCircular.Web.csproj` con Visual Studio 2022 o posterior, o ejecutar `dotnet restore` y `dotnet run` dentro de la carpeta.
3. Abrir la URL HTTPS mostrada en consola.
4. Desde Inicio entrar a los tres tipos de paneles. Estos vínculos son solo de previsualización y NO están protegidos en esta fase.

## Integración a una solución existente
- Copiar carpetas `Controllers`, `Views`, `wwwroot`, `Models`, `Data`, `Services`, `ViewModels` **revisando conflictos**.
- Si ya tenés `Program.cs`, incorporar `AddControllersWithViews`, `UseStaticFiles`, routing y `MapControllerRoute` sin borrar los servicios existentes.
- Conservar el namespace del proyecto o reemplazar `EcoCircular.Web` por el namespace real.
- NO reemplazar modelos/DbContext ya scaffolded: esta entrega no los genera ni toca tablas.

## Estado y limitaciones
- Las rutas GET y navegación están creadas; los formularios no escriben en la base de datos.
- No hay login real, sesiones ni autorización todavía. No publicar esta fase en internet como si fuera aplicación lista para producción.
- No hay API de mapas instalada; el mapa es un espacio reservado y presenta alternativa visual para listado.
- No hay exportador PDF ni gráficos funcionales; los espacios y controles están preparados.
- Los select contienen **valores ilustrativos**; conectar posteriormente a los catálogos reales.
- La cadena de conexión es solo ejemplo de SQL Server Express. **Nunca guardar credenciales en Git.**
- No se crea ni altera la base `EcoCircularG5`.

## Próximas etapas
1. Integrar entidades y DbContext Database First de `EcoCircularG5`.
2. Autenticación con hash+sal, roles y autorización en servidor.
3. Servicios de negocio, validación, auditoría y transacciones.
4. CRUD real de materiales, publicaciones, ofertas, intercambios, centros y cooperativas.
5. Leaflet/mapas, métricas y reportes PDF.

## Requerimientos fuente
Primer avance del Grupo 5: RF-01 a RF-38, RNF-01 a RNF-21, casos de uso. Se cubren las **vistas previstas**; no se declara que los requerimientos funcionales estén implementados.
