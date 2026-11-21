# EcoCircular — Actualización sobre Integracion-Final

**Base:** `EcoCircular(1).zip` recibido en este chat. Este ZIP lleva **solo archivos nuevos o modificados**.

## Instalación

1. Respaldar EcoCircularG5 y hacer un commit de los archivos actuales en `Integracion-Final`.
2. Detener la aplicación.
3. Ejecutar en SSMS `SQL/02_NOTIFICACIONES_LEIDAS.sql` en la instancia donde existe `EcoCircularG5` (es idempotente, solo crea una tabla nueva).
4. Copiar los archivos del ZIP encima del proyecto actual, en la carpeta que contiene `EcoCircular.csproj` y `Program.cs`. Reemplazar los coincidentes.
5. Abrir `EcoCircular.csproj` (.NET 10) y recompilar. No usar `EcoCircular.Web.csproj` (.NET 8).
6. Iniciar y probar con usuarios de cada rol.
7. Antes de subir, revisar `git diff`/Cambios y hacer commit en `Integracion-Final`.

## Corregido e implementado

- **EC-001.** Buscar centros desde inicio envía material y ubicación reales al mapa, donde filtra por material aceptado y por cantón/distrito/provincia/nombre/dirección.
- **EC-002.** Campanita muestra eventos reales de ofertas y recolecciones del usuario autenticado, sin mezclar otras cuentas. Permite marcar notificación leída y marcar todas. El estado leído se almacena en `NotificacionesLeidas`.
- **EC-003.** Panel Ciudadano: KPIs y gráficos con datos por cuenta de SQL Server, publicaciones, actividad y entregas reales. Se eliminan números inventados. "Ofertas por vencer" se cambia a "Ofertas pendientes" porque no se implementó vencimiento universal en el modelo.
- **EC-004.** Barra de búsqueda superior conecta con `/Home/Buscar?q=...`: materiales, publicaciones, centros y cooperativas.
- **Inicio público.** Centro destacado, publicaciones recientes, kilos registrados, número de centros y cooperativas salen de APIs reales; la explicación de cómo se reciclan materiales continúa como contenido educativo, no como trazabilidad individual.
- **Administración.** Listados de usuarios, materiales, categorías, unidades y publicaciones conectados a BD. Edición de usuarios, creación/edición/activación de categorías y materiales, y creación/edición de unidades mediante API protegida. El listado de publicaciones es de consulta, no modifica estados.
- Se eliminaron las acciones `data-prototype-form`/`data-prototype-click` y el toast de prototipo de las vistas auditadas.

## Nuevas rutas

- `GET /api/portal/mi-resumen` — rol Ciudadano.
- `GET /api/portal/notificaciones` — usuario autenticado.
- `POST /api/portal/notificaciones/leer` — marca el evento válido del usuario como leído, cuerpo `{ "clave": "..." }`.
- `POST /api/portal/notificaciones/leidas` — marca todas las notificaciones visibles como leídas.
- `GET /api/administracion/usuarios/roles` — rol Administrador.
- `GET /api/administracion/supervision/publicaciones` — rol Administrador.
- `GET /Home/Buscar?q=PET` — búsqueda pública.

## Pruebas manuales obligatorias

1. **Público:** Inicio -> seleccionar material -> digitar Curridabat -> Buscar centros. El mapa debe filtrar y no mostrar toast de prototipo; revisar que los filtros sin coincidencia muestren 0 resultados.
2. **Ciudadano:** Barra Buscar -> PET -> ver resultados reales; abrir una publicación y volver.
3. **Ciudadano:** Abrir `/Usuario` con dos cuentas distintas. Comparar KPI y publicaciones con SQL para cada cuenta. No deben mezclarse.
4. **Ofertas:** Enviar oferta desde una cuenta a publicación de otra. En la cuenta propietaria revisar campanita; abrir evento y después de recargar debe figurar leído. Marcar todas.
5. **Cooperativa:** Revisar notificaciones y solicitudes de recolección correspondientes a sus centros.
6. **Administrador:** `/Administracion/Usuarios` -> Editar **otro** usuario -> Guardar. Revisar materiales/categorías/unidades; crear un registro de prueba y modificarlo. Revisar listado completo de publicaciones.
7. **Seguridad:** desde cuenta Ciudadano intentar llamar `/api/administracion/usuarios`: debe devolver 403.
8. Abrir F12 y capturar cualquier error de API, JavaScript, CSRF o SQL para corregirlo.

## Limitaciones y precauciones

- **No fue posible compilar con .NET 10 ni conectar a tu SQL Server desde este entorno**. El JavaScript pasó `node --check`; las pruebas funcionales quedan pendientes en tu equipo. No considerar todo aprobado hasta probarlo.
- La campanita consulta eventos cuando se abre y al cargar el panel; no funciona como push, email ni notificación nativa.
- La marca de tiempo de recolección puede mostrar fecha de creación aunque luego cambie el estado, porque el esquema actual no registra una fecha por transición.
- La búsqueda global muestra hasta 50 publicaciones del término; la supervisión administrativa muestra los 500 registros más recientes.
- "Cómo llegar" abre el mapa; ruta física/tiempo de conducción real no está calculado.
- No se implementó generación de PDF en servidor ni una trazabilidad individual completa; el reporte impreso existente se conserva.
- La edición de estados de publicaciones desde administrador no se agregó: no existía lógica de moderación auditada en el backend revisado.
- No publicar contraseñas ni datos de prueba en producción.
