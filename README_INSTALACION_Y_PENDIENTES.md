# EcoCircular – Parche de finalización (entrega incremental)

Base: `EcoCircular(2).zip`, rama prevista `Integracion-Final`.

## Importante: alcance real
Esta entrega IMPLEMENTA las correcciones descritas abajo. NO equivale a completar automáticamente los 33 hallazgos de la auditoría. No se ejecutó compilación .NET 10 ni SQL Server en este entorno. No hay migración SQL obligatoria.

## Correcciones incorporadas
1. Detalle de oferta: deja de ser prototipo y consulta API con autorización según usuario; enlaces desde listas de ofertas.
2. Detalle de intercambio: deja de ser prototipo y consulta API con autorización; enlaces desde listado de intercambios.
3. Módulo Mi organización: ahora presenta los datos reales de la cooperativa vinculada.
4. Edición de organización: formulario real para correo/teléfono/dirección/descripción. Nombre legal, cédula y estado no editables por cooperativas.
5. Materiales de cooperativa: capacidad de quitar asociaciones con control de pertenencia.
6. Administrador: consulta centros y cooperativas, incluidos los inactivos; botones para activar/desactivar.
7. Recolección completada: atribuye el peso al usuario solicitante para las estadísticas ciudadanas, no al operador que atiende.
8. Solicitudes: valida unidad existente y evita fechas solicitadas anteriores al día actual.
9. Completar recolección: sustituye el prompt de peso por un formulario flotante con peso y observaciones.
10. Mapa: filtra material desde el endpoint SQL (en vez de consultar materiales por cada centro); conserva ubicación textual.
11. Diagnóstico de conexión: accesible solo para Administradores en Desarrollo, sin revelar excepciones.
12. Moderación básica: el administrador puede retirar una publicación `Disponible` registrando motivo en auditoría. No reactiva automáticamente publicaciones ni modifica acuerdos reservados.
13. Centros públicos: no muestra centros vinculados a cooperativas inactivas.

## Aplicación
1. Realizá `git status` y confirmá que no existan cambios locales sin guardar. Creá commit de respaldo en `Integracion-Final`.
2. Detené Visual Studio / la aplicación web.
3. Descomprimí el ZIP y copiá las carpetas de código a la carpeta donde está `EcoCircular.csproj`, conservando rutas.
4. Recompilá solución en Visual Studio. Si aparece error, NO hagás push; compartí error completo.
5. Probá primero rutas de lectura y luego operaciones de escritura.
6. Confirmá los cambios y subilos cuando Joel termine las pruebas.

## Pruebas sugeridas
- Ciudadano A y B: enviar oferta, abrir `/Ofertas/Detalle/{id}`; un tercer usuario NO debería poder acceder al dato.
- Ciudadano: aceptar oferta, abrir `/Intercambios/Detalle/{id}`; validar permiso y enlaces.
- Cooperativa: `/PanelCooperativa/MiOrganizacion` muestra su cooperativa, editar correo y volver a consultar; otro usuario cooperativa no debe poder alterar esta organización.
- Cooperativa: agregar y quitar material, verificar en SQL que no se borren materiales globales.
- Cooperativa: completar una recolección; usuario solicitante debe visualizar peso en resumen personal. El movimiento debe tener IdUsuario = usuario solicitante.
- Administrador: desactivar centro o cooperativa y reactivarlo desde el mismo listado, sin perder visibilidad administrativa.
- Administrador: retirar una publicación Disponible con motivo; verificar Estado Cancelada y auditoría. No intentar en Reservada/Finalizada.
- Visitante: filtrar mapa por material y ubicación; comprobar JSON correcto y centros activos.
- Visitante: `/PruebaConexion` devuelve rechazo o redirección; Administrador en producción obtiene 404.

## Pendientes NO resueltos en este parche
- Crear/vincular cooperativa y responsable de forma atómica; selección explícita de cooperativa si un usuario pertenece a más de una.
- Transiciones y devolución parcial de intercambios; los acuerdos cancelados no reabren ofertas previamente rechazadas.
- Panel administrativo completo: estados y miembros, factores ambientales con control de vigencia.
- Reporte PDF generado en servidor (actualmente impresión del navegador).
- Eventos históricos de notificaciones con fecha real de cambio; el esquema reconstruye eventos de estados actuales.
- Búsqueda global paginada desde servidor y geolocalización con distancia visible/orden consistente.
- Restricciones de unidades según material y política de cambios de materiales cuando existen solicitudes.
- Auditoría integral de operaciones y pruebas de seguridad/rendimiento.
- Dos proyectos `.csproj`: no eliminar `EcoCircular.Web.csproj` hasta verificar referencia y arranque; el parche NO lo borra.
- Los archivos `wwwroot/uploads` ignorados por Git necesitan distribución aparte para equipos de prueba.

## Sobre SQL Server
Este paquete no crea nuevas tablas, ni sobreescribe registros. No hay script SQL para ejecutar. **Realizá respaldo de EcoCircularG5 antes de pruebas de escritura.**

## Comprobaciones posibles aquí
- Sintaxis JavaScript comprobada con `node --check`.
- Código C# cotejado manualmente con el esquema/contratos adjuntos; **sin compilación ni conexión a base**.

## Seguridad de documentación
Se inspeccionaron archivos textuales del ZIP buscando patrones de instrucciones ocultas o de sustitución de prompt; no aparecieron coincidencias evidentes. Esto no es un análisis forense de binarios.
