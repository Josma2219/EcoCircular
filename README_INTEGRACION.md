# EcoCircular · Integración incremental (rama Integracion-Final)

Contiene **tres bloques**: (1) autenticación y perfiles; (2) catálogo, detalle y creación de publicaciones con imágenes; (3) envío y gestión de ofertas, listado/cancelación de publicaciones e intercambios, cierre de entregas. Los archivos del ZIP son **solo nuevos o modificados**; no incluye entidades ni base de datos.

## Instalación

1. Guardar un commit en la rama `Integracion-Final`.
2. Copiar las carpetas del ZIP sobre la raíz **del proyecto que contiene `Program.cs` y `EcoCircular.csproj`**, no sobre una carpeta superior. Reemplazar únicamente los archivos del ZIP.
3. Ejecutar `dotnet build EcoCircular.csproj` o `Compilar > Recompilar solución` en Visual Studio.
4. Iniciar con HTTPS y la conexión `EcoCircularConnection` a la BD `EcoCircularG5`.
5. No usar `EcoCircular.Web.csproj` (legado .NET 8). No se eliminó en este parche.

## Pruebas manuales sugeridas

- Registrar ciudadano desde `/Cuenta/Registro`; confirmar registro en `dbo.Usuarios`. La cuenta pública **no puede escoger rol Cooperativa/Administrador**.
- Ingresar desde `/Cuenta/Ingresar` con correo/contraseña válidos; comprobar cookie de autenticación y que `/Administracion` rechace al ciudadano.
- Actualizar datos en `/Cuenta/Perfil`, cambiar contraseña, verificar cierre de sesión y reingreso.
- Consultar `/Publicaciones` sin sesión, probar búsqueda/paginación; crear una publicación con ciudadano.
- Abrir `/Publicaciones/Detalle/{id}`; subir imágenes opcionales; desde otra cuenta enviar oferta en `/Ofertas/Enviar/{id}`.
- Revisar `/Ofertas/Recibidas` y `/Ofertas/Enviadas` con ambos usuarios; aceptar o rechazar ofertas.
- Confirmar que no se puede enviar ofertas sin iniciar sesión, ni crear publicaciones como cooperativa.

## Estado y limitaciones

- Es **integración funcional inicial**, no la aplicación completa: faltan conectar cooperativas, centros, mapas, estadísticas y paneles administrativos.
- Permanecen componentes `data-prototype-*` únicamente en vistas no integradas. **No se debe considerar que ejecutan operaciones reales**.
- El cliente de API solicita token antifalsificación, usa cookies `SameSite`, y no confía en roles enviados desde el navegador.
- La contraseña no se almacena en JavaScript. La validación definitiva se realiza en los endpoints del servidor.
- Este entorno no dispone de SDK de .NET ni de una instancia de SQL Server para una compilación o prueba extremo a extremo. Validar localmente.
- **Importante:** algunos paneles muestran datos simulados y quedan pendientes; no usar sus cifras como información real.
