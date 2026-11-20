# EcoCircular — Fase 3, bloque 2

Actualización incremental del backend para imágenes de publicaciones y contactos de intercambios.

## Instalación

1. Guardar cambios en Git.
2. Copiar `Controllers`, `Models`, `Services` y `Configuration` al proyecto, respetando las rutas.
3. Reemplazar únicamente `Configuration/EcoCircularBackendExtensions.cs` si aún coincide con la versión del bloque anterior. Si tu archivo ya tiene otros registros, agregar solamente las dos líneas de `AddScoped`.
4. Compilar y ejecutar. No se modifica `Views/`, `wwwroot/css/`, controladores MVC ni `Program.cs`.
5. No requiere paquetes NuGet o cambios SQL adicionales.

## Endpoints

- GET `/api/intercambios/publicaciones/{id}/imagenes`: listado público si la publicación está disponible; propietario/admin pueden consultar la propia.
- POST `/api/intercambios/publicaciones/{id}/imagenes`: `multipart/form-data`, campo `archivo`, sesión Ciudadano y `X-CSRF-TOKEN` válido.
- PATCH `/api/intercambios/publicaciones/{id}/imagenes/{imagen}/principal`: establecer principal, solo propietario y publicación disponible, token CSRF.
- DELETE `/api/intercambios/publicaciones/{id}/imagenes/{imagen}`: eliminar imagen propia, token CSRF.
- GET `/api/intercambios/ofertas/{id}/contacto`: requiere autenticación. Solo participantes de oferta aceptada con acuerdo Acordado/Completado o administrador. No expone contacto antes del acuerdo.

Para obtener CSRF, utilizar el endpoint ya incorporado en el bloque de seguridad (ver su README). Todas las rutas mutadoras requieren el token `X-CSRF-TOKEN` porque usan `ValidateAntiForgeryToken`.

## Pruebas sugeridas

1. Como ciudadano, crear una publicación mediante el endpoint anterior.
2. Subir un JPG pequeño; comprobar que es principal. Subir un PNG; comprobar que no sustituye automáticamente al principal.
3. Cambiar la principal, consultar nuevamente y verificar un único `esPrincipal=true`.
4. Intentar subir PDF, archivo de más de 2 MB, una séptima imagen o modificar publicación ajena. Deben rechazarse.
5. Borrar la principal y verificar la reasignación automática de otra imagen.
6. Intentar consultar contacto de una oferta Pendiente. Debe responder 404. Tras aceptación y acuerdo, solo las partes deben verlo.

## Consideraciones

- Se usan nombres aleatorios para los archivos; solo se aceptan cabeceras JPEG y PNG, no la extensión ni el MIME proporcionado por el cliente.
- El almacenamiento es local bajo `wwwroot/uploads/publicaciones`. Para un despliegue con varios servidores deberá usarse almacenamiento compartido o de objetos.
- Este módulo no limpia imágenes asociadas a publicaciones canceladas, ni modifica estados de intercambio.
- Los archivos de imagen se sirven estáticamente; la API evita mostrar las rutas de publicaciones no visibles, pero una URL compartida es accesible sin autenticación.
- No se ejecutaron pruebas reales con SQL Server en este entorno; validar con el proyecto antes de publicar.
