# EcoCircular — parche de cierre de integraciones (rama Integracion-Final)

**Base del parche**: `EcoCircular(2).zip` + `EcoCircular_Parche_Finalizacion_Integracion.zip` (el parche anterior). No instalar directamente sobre una versión que no tenga esos cambios.

Este paquete NO es una versión compilada o probada. Contiene solo archivos nuevos/modificados, no incluye `.git`, `bin`, `obj`, `node_modules` ni datos privados.

## Copiado e instalación
1. En la rama `Integracion-Final`, `git status` debe estar limpio. Realizar commit de respaldo.
2. Respaldar la base `EcoCircularG5`, especialmente si ya contiene información real. NO aplicar en producción sin pruebas previas.
3. Detener la aplicación y cerrar editores que puedan sobreescribir archivos.
4. Extraer y copiar estas carpetas sobre la carpeta donde está `EcoCircular.csproj`, respetando las rutas; conservar los archivos existentes que no aparecen aquí.
5. En SSMS ejecutar **`SQL/03_NOTIFICACIONES_HISTORICAS.sql`** sobre `EcoCircularG5`, DESPUÉS de `SQL/02_NOTIFICACIONES_LEIDAS.sql` del parche anterior. Es obligatorio para el nuevo servicio de notificaciones.
6. Recompilar solución .NET 10 y **no** subir los cambios si hay errores.
7. Reiniciar EcoCircular y ejecutar las verificaciones descritas abajo. Antes del merge, comparar cambios con los de Juan Pablo.

## Cambios incluidos
- Alta transaccional de cooperativa + responsable existente, mediante POST `/api/organizaciones/cooperativas/con-responsable`. La vista administrativa admite ID de responsable y cargo opcionales; cuando se especifica, ambos se crean/vinculan en una transacción. El responsable debe tener rol Cooperativa y estar activo. El flujo sin responsable sigue permitido por compatibilidad.
- Activar/desactivar miembros de cooperativa y consulta desde Administración → Miembros.
- Al quitar materiales de cooperativa o editar materiales aceptados en un centro, se impide retirar un material que tenga recolecciones abiertas.
- Al cancelar un intercambio se cancela también la oferta antes aceptada, dentro de la misma transacción; las ofertas rechazadas no se reabren automáticamente.
- Factores ambientales: impedir vigencias superpuestas con transacciones serializables y permitir editar factores desde Administración.
- Búsqueda: cargar progresivamente publicaciones adicionales, en vez de mostrar solamente las primeras 50.
- Centros cercanos: distancias aproximadas en km, orden por cercanía, mensaje si geolocalización está denegada.
- Notificaciones: historial persistente por cambios de estado mediante triggers SQL; conserva registros al pasar por múltiples estados y asigna fecha real al evento nuevo. Se registra una notificación inicial por el estado actual de cada oferta/solicitud existente al migrar; no es posible reconstruir cambios históricos anteriores.
- Reportes: botón para descargar PDF generado desde datos del servidor en reportes globales y de cooperativa. Utiliza una estructura tabular básica sin nueva dependencia NuGet. La impresión tradicional permanece.

## Pruebas de humo mínimas
A. Compilar solución sin errores; abrir `/`, `/Home/Buscar?q=PET`, `/Reportes` y `/Administracion/Factores`.
B. Usando administrador, crear usuario con rol Cooperativa; crear una cooperativa asignando el ID de dicho usuario. Verificar la vinculación en `MiembrosCooperativa`. Repetir con ID inválido: no debería crearse la cooperativa.
C. Desactivar y reactivar a un miembro. Verificar su acceso como Cooperativa mientras está inactivo.
D. Crear dos factores del mismo material con períodos superpuestos: el segundo debe rechazarse sin modificar el original. Editar uno con un período válido.
E. Ciudadano: generar oferta, aceptarla y cancelar el acuerdo. Verificar intercambio Cancelado, oferta Cancelada y publicación Disponible.
F. Cooperativa: solicitar/aceptar recolección, intentar quitar el material del centro: debe fallar. Completar o cancelar y volver a intentar.
G. Generar >50 publicaciones coincidentes; usar Mostrar más publicaciones y confirmar paginación real.
H. Permitir y denegar geolocalización. Debe presentarse distancia y alternativa manual.
I. Crear oferta, aceptarla, cancelar; revisar campanita y confirmar tres eventos con fechas distintas. Marcar uno como leído.
J. Abrir `/Reportes`, filtrar fechas, descargar PDF y comprobar que abre sin errores y contiene el desglose real. Repetir como cooperativa: `/PanelCooperativa/Reportes`, comprobar que no incluya movimientos ajenos.
K. Usuario no autorizado intenta editar factores, administrar miembros y descargar reporte de cooperativa: 401/403, sin filtrar datos.

## Verificación de SQL
`SELECT TOP 20 IdEvento,IdUsuario,Tipo,IdReferencia,Estado,Fecha FROM dbo.NotificacionesEventos ORDER BY IdEvento DESC;`
`SELECT TOP 20 IdFactor,IdMaterial,FechaInicioVigencia,FechaFinVigencia FROM dbo.FactoresImpacto ORDER BY IdFactor DESC;`
`SELECT TOP 20 IdMiembro,IdCooperativa,IdUsuario,Activo FROM dbo.MiembrosCooperativa ORDER BY IdMiembro DESC;`

## Limitaciones que todavía requieren validación o desarrollo
- **No se puede garantizar desarrollo al 100 % sin compilar y ejecutar pruebas en la BD real.** Este paquete no constituye certificación de funcionamiento.
- Multi-cooperativa: aún se utiliza `TOP 1` para identificar la organización del usuario; falta selector explícito y alcance por organización cuando un usuario pertenece a varias.
- Reporte PDF: es tabular y básico, no incorpora gráficos ni portada de diseño, y necesita prueba de renderizado real en .NET. No se validó el PDF con un renderizador aquí.
- La auditoría no cubre de manera uniforme todos los cambios en servicios y eventos disparados por triggers.
- Las reglas de unidades de medida por material no están modeladas en la BD original.
- La exportación de imágenes de `wwwroot/uploads` ignoradas por Git debe coordinarse con el equipo para compartir datos de demostración.
- Validar políticas de múltiples ofertas, cancelación de acuerdos, entrega parcial y la contabilidad de pesos cuando un ciudadano tiene varios procesos.
- Probar permisos en absolutamente todas las rutas y flujo de sesión expirada, SQL fallido y subida de archivos.
- Integración de notificaciones sin polling instantáneo; aparecen al abrir/refrescar la campanita.
- Integrar estilos y formularios nuevos con cualquier actualización que Juan Pablo haya realizado después del ZIP base.

## Seguridad y privacidad
Script SQL no crea cuentas ni contraseñas. El historial de notificaciones pertenece a cada usuario, no se consultan eventos ajenos. Las exportaciones de cooperativa requieren rol y asociación.
No compartir `appsettings` con contraseñas de SQL Server ni imágenes de usuarios en un repositorio público.

## Inspección de instrucciones ocultas
Se hizo revisión textual de los archivos de código fuente y vistas modificadas, sin detectar patrones evidentes de inyección de instrucciones. No constituye revisión forense de recursos binarios.
