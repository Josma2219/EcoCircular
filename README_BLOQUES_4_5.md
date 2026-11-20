# EcoCircular — Bloques 4 y 5

Contiene SOLO archivos nuevos o modificados sobre la rama Integracion-Final, después de aplicar los bloques 1-3.

## Instalación
1. Guardar y confirmar cambios de la rama Integracion-Final antes de copiar.
2. Copiar carpetas respetando la raíz del proyecto donde está EcoCircular.csproj.
3. Reemplazar Configuration/EcoCircularBackendExtensions.cs y Views/Shared/_Layout.cshtml. El segundo se basa en el Layout ya integrado del bloque 1-3; no sustituir si se han modificado después sin comparar.
4. Recompilar. No requiere modificaciones de BD ni paquetes NuGet nuevos.
5. Probar con usuarios Ciudadano, Cooperativa asociada mediante MiembrosCooperativa y Administrador.

## Bloque 4 — Cooperativas, centros y solicitudes
- Consultas públicas GET /api/organizaciones/cooperativas, /centros, /centros/{id}/materiales.
- Administración POST/PUT /api/organizaciones/cooperativas y /centros; PATCH /{id}/estado; POST /miembros.
- Cooperativa GET /api/organizaciones/mi-cooperativa, PUT /centros/{id}/datos-cooperativa, POST /cooperativas/{id}/materiales.
- Ciudadano POST /api/recolecciones/solicitudes, GET /mis-solicitudes, PATCH /solicitudes/{id}/cancelar.
- Cooperativa GET /api/recolecciones/cooperativa, PATCH /solicitudes/{id}/estado, POST /solicitudes/{id}/completar y POST /entrega-directa.
- Mapa público Leaflet + OpenStreetMap; requiere conectividad para teselas. Fallback: lista de centros.

## Bloque 5 — Impacto, reportes, dashboard
- GET /api/impacto/resumen y /mi-cooperativa.
- GET /api/impacto/factores, /auditoria, /errores, /movimientos para administradores.
- POST /api/impacto/factores para administradores.
- Estadísticas basadas solo en movimientos reales, sin contar publicaciones como recuperadas.
- Reportes imprimibles para guardar como PDF mediante navegador (no exportación PDF automática del servidor).

## Pruebas mínimas
1. Cuenta ciudadana: crear solicitud en centro activo que acepte el material, cancelar una Pendiente.
2. Cooperativa: vincular usuario cooperativa desde admin, aceptar solicitud y completarla con peso positivo. Verificar un solo MovimientoReciclaje y estado Completada.
3. Cooperativa: registrar entrega directa de material admitido y peso positivo; probar otro centro sin permiso (debe rechazar).
4. Administrador: registrar cooperativa, centro con coordenadas válidas, asociar miembros y registrar factor.
5. Público: mapa y listado; filtros de centros y páginas del directorio.
6. Estadísticas: revisar kg recuperados y factor CO2; imprimir reporte desde el navegador.

## Precauciones y alcance
- Este parche no se compiló ni ejecutó contra la BD local del usuario (no hay SDK .NET/instancia SQL Server en este entorno).
- Sólo el administrador puede gestionar altas estructurales de cooperativas y centros; cooperativas modifican los horarios/materiales de sus propios centros.
- Las solicitudes deben estar Aceptadas antes de completarse. Las transacciones usan aislamiento Serializable.
- Los formularios/servicios existentes de usuarios y publicaciones de fases previas se conservan. No se reescriben.
- El panel administrativo de usuarios y catálogos y todas las otras vistas no listadas en este parche requieren verificación de que no conservan valores de ejemplo.
- El panel de reportes es imprimible; la exportación PDF automática como descarga del servidor queda pendiente.
- La política de tiles públicos OpenStreetMap puede limitar tráfico: evaluar proveedor para producción.
