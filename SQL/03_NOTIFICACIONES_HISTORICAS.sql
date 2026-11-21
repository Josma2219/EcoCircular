USE EcoCircularG5;
GO
-- Ejecutar DESPUES de SQL/02_NOTIFICACIONES_LEIDAS.sql.
-- Las notificaciones se persisten por evento y no se reconstruyen desde el estado actual.
IF OBJECT_ID(N'dbo.NotificacionesEventos',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.NotificacionesEventos(
  IdEvento BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
  IdUsuario INT NOT NULL,
  Tipo VARCHAR(20) NOT NULL,
  IdReferencia INT NOT NULL,
  Estado VARCHAR(20) NOT NULL,
  Titulo NVARCHAR(250) NOT NULL,
  Url NVARCHAR(200) NOT NULL,
  Fecha DATETIME2(0) NOT NULL DEFAULT SYSUTCDATETIME(),
  CONSTRAINT FK_NotificacionesEventos_Usuarios FOREIGN KEY(IdUsuario) REFERENCES dbo.Usuarios(IdUsuario)
 );
 CREATE INDEX IX_NotificacionesEventos_Usuario_Fecha ON dbo.NotificacionesEventos(IdUsuario,Fecha DESC,IdEvento DESC);
END;
GO
-- Migración inicial: únicamente estado ACTUAL por cada registro existente.
-- El historial anterior a esta migración no puede reconstruirse con fiabilidad.
IF NOT EXISTS(SELECT 1 FROM dbo.NotificacionesEventos WHERE Tipo='Oferta')
BEGIN
 INSERT dbo.NotificacionesEventos(IdUsuario,Tipo,IdReferencia,Estado,Titulo,Url,Fecha)
 SELECT p.IdUsuario,'Oferta',o.IdOferta,o.Estado,CONCAT(N'Oferta ',LOWER(o.Estado),N': ',p.Titulo),N'/Ofertas/Recibidas',COALESCE(o.FechaRespuesta,o.FechaOferta)
 FROM dbo.Ofertas o JOIN dbo.Publicaciones p ON p.IdPublicacion=o.IdPublicacion
 UNION ALL
 SELECT o.IdUsuarioOfertante,'Oferta',o.IdOferta,o.Estado,CONCAT(N'Tu oferta está ',LOWER(o.Estado),N': ',p.Titulo),N'/Ofertas/Enviadas',COALESCE(o.FechaRespuesta,o.FechaOferta)
 FROM dbo.Ofertas o JOIN dbo.Publicaciones p ON p.IdPublicacion=o.IdPublicacion
 WHERE o.IdUsuarioOfertante<>p.IdUsuario;
END;
GO
IF NOT EXISTS(SELECT 1 FROM dbo.NotificacionesEventos WHERE Tipo='Recoleccion')
BEGIN
 INSERT dbo.NotificacionesEventos(IdUsuario,Tipo,IdReferencia,Estado,Titulo,Url,Fecha)
 SELECT s.IdUsuario,'Recoleccion',s.IdSolicitud,s.Estado,CONCAT(N'Recolección ',LOWER(s.Estado),N': ',mat.Nombre),N'/Recolecciones/MisSolicitudes',s.FechaCreacion
 FROM dbo.SolicitudesRecoleccion s JOIN dbo.Materiales mat ON mat.IdMaterial=s.IdMaterial
 UNION ALL
 SELECT mc.IdUsuario,'Recoleccion',s.IdSolicitud,s.Estado,CONCAT(N'Solicitud ',LOWER(s.Estado),N': ',mat.Nombre),N'/PanelCooperativa/Recolecciones',s.FechaCreacion
 FROM dbo.SolicitudesRecoleccion s JOIN dbo.Materiales mat ON mat.IdMaterial=s.IdMaterial
 JOIN dbo.CentrosAcopio c ON c.IdCentro=s.IdCentro
 JOIN dbo.MiembrosCooperativa mc ON mc.IdCooperativa=c.IdCooperativa AND mc.Activo=1
 WHERE mc.IdUsuario<>s.IdUsuario;
END;
GO
CREATE OR ALTER TRIGGER dbo.TR_Notificaciones_Ofertas ON dbo.Ofertas AFTER INSERT,UPDATE AS
BEGIN
 SET NOCOUNT ON;
 INSERT dbo.NotificacionesEventos(IdUsuario,Tipo,IdReferencia,Estado,Titulo,Url)
 SELECT p.IdUsuario,'Oferta',i.IdOferta,i.Estado,CONCAT(N'Oferta ',LOWER(i.Estado),N': ',p.Titulo),N'/Ofertas/Recibidas'
 FROM inserted i LEFT JOIN deleted d ON d.IdOferta=i.IdOferta
 JOIN dbo.Publicaciones p ON p.IdPublicacion=i.IdPublicacion
 WHERE d.IdOferta IS NULL OR d.Estado<>i.Estado
 UNION ALL
 SELECT i.IdUsuarioOfertante,'Oferta',i.IdOferta,i.Estado,CONCAT(N'Tu oferta está ',LOWER(i.Estado),N': ',p.Titulo),N'/Ofertas/Enviadas'
 FROM inserted i LEFT JOIN deleted d ON d.IdOferta=i.IdOferta
 JOIN dbo.Publicaciones p ON p.IdPublicacion=i.IdPublicacion
 WHERE (d.IdOferta IS NULL OR d.Estado<>i.Estado) AND i.IdUsuarioOfertante<>p.IdUsuario;
END;
GO
CREATE OR ALTER TRIGGER dbo.TR_Notificaciones_Recolecciones ON dbo.SolicitudesRecoleccion AFTER INSERT,UPDATE AS
BEGIN
 SET NOCOUNT ON;
 INSERT dbo.NotificacionesEventos(IdUsuario,Tipo,IdReferencia,Estado,Titulo,Url)
 SELECT i.IdUsuario,'Recoleccion',i.IdSolicitud,i.Estado,CONCAT(N'Recolección ',LOWER(i.Estado),N': ',m.Nombre),N'/Recolecciones/MisSolicitudes'
 FROM inserted i LEFT JOIN deleted d ON d.IdSolicitud=i.IdSolicitud
 JOIN dbo.Materiales m ON m.IdMaterial=i.IdMaterial
 WHERE d.IdSolicitud IS NULL OR d.Estado<>i.Estado
 UNION ALL
 SELECT mc.IdUsuario,'Recoleccion',i.IdSolicitud,i.Estado,CONCAT(N'Solicitud ',LOWER(i.Estado),N': ',m.Nombre),N'/PanelCooperativa/Recolecciones'
 FROM inserted i LEFT JOIN deleted d ON d.IdSolicitud=i.IdSolicitud
 JOIN dbo.CentrosAcopio c ON c.IdCentro=i.IdCentro
 JOIN dbo.Materiales m ON m.IdMaterial=i.IdMaterial
 JOIN dbo.MiembrosCooperativa mc ON mc.IdCooperativa=c.IdCooperativa AND mc.Activo=1
 WHERE (d.IdSolicitud IS NULL OR d.Estado<>i.Estado) AND mc.IdUsuario<>i.IdUsuario;
END;
GO
SELECT COUNT(*) AS TotalNotificaciones FROM dbo.NotificacionesEventos;
GO
