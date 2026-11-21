USE EcoCircularG5;
GO
IF OBJECT_ID(N'dbo.NotificacionesLeidas',N'U') IS NULL
BEGIN
 CREATE TABLE dbo.NotificacionesLeidas(
   IdUsuario INT NOT NULL,
   Clave NVARCHAR(120) NOT NULL,
   FechaLectura DATETIME2(0) NOT NULL CONSTRAINT DF_NotificacionesLeidas_Fecha DEFAULT SYSUTCDATETIME(),
   CONSTRAINT PK_NotificacionesLeidas PRIMARY KEY(IdUsuario,Clave),
   CONSTRAINT FK_NotificacionesLeidas_Usuarios FOREIGN KEY(IdUsuario) REFERENCES dbo.Usuarios(IdUsuario)
 );
END;
GO
