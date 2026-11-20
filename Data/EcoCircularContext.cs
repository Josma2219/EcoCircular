using System;
using System.Collections.Generic;
using EcoCircular.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace EcoCircular.Data;

public partial class EcoCircularContext : DbContext
{
    public EcoCircularContext(DbContextOptions<EcoCircularContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Auditorium> Auditoria { get; set; }

    public virtual DbSet<BitacoraErrore> BitacoraErrores { get; set; }

    public virtual DbSet<CategoriasMaterial> CategoriasMaterials { get; set; }

    public virtual DbSet<CentrosAcopio> CentrosAcopios { get; set; }

    public virtual DbSet<Cooperativa> Cooperativas { get; set; }

    public virtual DbSet<FactoresImpacto> FactoresImpactos { get; set; }

    public virtual DbSet<ImagenesPublicacion> ImagenesPublicacions { get; set; }

    public virtual DbSet<Intercambio> Intercambios { get; set; }

    public virtual DbSet<Materiale> Materiales { get; set; }

    public virtual DbSet<MaterialesAceptadosCentro> MaterialesAceptadosCentros { get; set; }

    public virtual DbSet<MaterialesCooperativa> MaterialesCooperativas { get; set; }

    public virtual DbSet<MiembrosCooperativa> MiembrosCooperativas { get; set; }

    public virtual DbSet<MovimientosReciclaje> MovimientosReciclajes { get; set; }

    public virtual DbSet<Oferta> Ofertas { get; set; }

    public virtual DbSet<Publicacione> Publicaciones { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<SolicitudesRecoleccion> SolicitudesRecoleccions { get; set; }

    public virtual DbSet<UnidadesMedidum> UnidadesMedida { get; set; }

    public virtual DbSet<Usuario> Usuarios { get; set; }

    public virtual DbSet<VwImpactoEstimado> VwImpactoEstimados { get; set; }

    public virtual DbSet<VwReciclajeMensual> VwReciclajeMensuals { get; set; }

    public virtual DbSet<VwReciclajePorCentro> VwReciclajePorCentros { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Auditorium>(entity =>
        {
            entity.HasKey(e => e.IdAuditoria).HasName("PK__Auditori__7FD13FA01FB99D26");

            entity.Property(e => e.Fecha).HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.Auditoria).HasConstraintName("FK_Auditoria_Usuarios");
        });

        modelBuilder.Entity<BitacoraErrore>(entity =>
        {
            entity.Property(e => e.Fecha).HasDefaultValueSql("(sysutcdatetime())", "DF_BitacoraErrores_Fecha");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.BitacoraErrores).HasConstraintName("FK_BitacoraErrores_Usuarios");
        });

        modelBuilder.Entity<CategoriasMaterial>(entity =>
        {
            entity.HasKey(e => e.IdCategoria).HasName("PK__Categori__A3C02A105EE01468");

            entity.Property(e => e.Activa).HasDefaultValue(true);
            entity.Property(e => e.FechaRegistro).HasDefaultValueSql("(sysutcdatetime())", "DF_CategoriasMaterial_FechaRegistro");
        });

        modelBuilder.Entity<CentrosAcopio>(entity =>
        {
            entity.HasKey(e => e.IdCentro).HasName("PK__CentrosA__20ACC134EFE44B17");

            entity.Property(e => e.Activo).HasDefaultValue(true);
            entity.Property(e => e.FechaRegistro).HasDefaultValueSql("(sysutcdatetime())", "DF_CentrosAcopio_FechaRegistro");

            entity.HasOne(d => d.IdCooperativaNavigation).WithMany(p => p.CentrosAcopios).HasConstraintName("FK_Centros_Cooperativas");
        });

        modelBuilder.Entity<Cooperativa>(entity =>
        {
            entity.HasKey(e => e.IdCooperativa).HasName("PK__Cooperat__44C46A1007DD054C");

            entity.Property(e => e.Activa).HasDefaultValue(true);
            entity.Property(e => e.FechaRegistro).HasDefaultValueSql("(sysutcdatetime())");
        });

        modelBuilder.Entity<FactoresImpacto>(entity =>
        {
            entity.HasKey(e => e.IdFactor).HasName("PK__Factores__8388623C8E8906EA");

            entity.HasOne(d => d.IdMaterialNavigation).WithMany(p => p.FactoresImpactos)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Factores_Materiales");
        });

        modelBuilder.Entity<ImagenesPublicacion>(entity =>
        {
            entity.HasKey(e => e.IdImagen).HasName("PK__Imagenes__B42D8F2AC0347ADC");

            entity.HasIndex(e => e.IdPublicacion, "UX_ImagenPrincipalPublicacion")
                .IsUnique()
                .HasFilter("([EsPrincipal]=(1))");

            entity.Property(e => e.FechaCarga).HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.IdPublicacionNavigation).WithOne(p => p.ImagenesPublicacion)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Imagenes_Publicaciones");
        });

        modelBuilder.Entity<Intercambio>(entity =>
        {
            entity.HasKey(e => e.IdIntercambio).HasName("PK__Intercam__20CD13E8235884A5");

            entity.Property(e => e.Estado).HasDefaultValue("Acordado");
            entity.Property(e => e.FechaAcuerdo).HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.IdOfertaNavigation).WithOne(p => p.Intercambio)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Intercambios_Ofertas");
        });

        modelBuilder.Entity<Materiale>(entity =>
        {
            entity.HasKey(e => e.IdMaterial).HasName("PK__Material__94356E58F7AD9A39");

            entity.Property(e => e.Activo).HasDefaultValue(true);
            entity.Property(e => e.FechaRegistro).HasDefaultValueSql("(sysutcdatetime())", "DF_Materiales_FechaRegistro");
            entity.Property(e => e.Reciclable).HasDefaultValue(true);

            entity.HasOne(d => d.IdCategoriaNavigation).WithMany(p => p.Materiales)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Materiales_Categorias");
        });

        modelBuilder.Entity<MaterialesAceptadosCentro>(entity =>
        {
            entity.HasKey(e => new { e.IdCentro, e.IdMaterial }).HasName("PK_MaterialesAceptados");

            entity.HasOne(d => d.IdCentroNavigation).WithMany(p => p.MaterialesAceptadosCentros)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Aceptados_Centros");

            entity.HasOne(d => d.IdMaterialNavigation).WithMany(p => p.MaterialesAceptadosCentros)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Aceptados_Materiales");
        });

        modelBuilder.Entity<MaterialesCooperativa>(entity =>
        {
            entity.HasOne(d => d.IdCooperativaNavigation).WithMany(p => p.MaterialesCooperativas)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_MatCoop_Cooperativas");

            entity.HasOne(d => d.IdMaterialNavigation).WithMany(p => p.MaterialesCooperativas)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_MatCoop_Materiales");
        });

        modelBuilder.Entity<MiembrosCooperativa>(entity =>
        {
            entity.HasKey(e => e.IdMiembro).HasName("PK__Miembros__7B9226C8A006A836");

            entity.Property(e => e.Activo).HasDefaultValue(true);
            entity.Property(e => e.FechaIngreso).HasDefaultValueSql("(CONVERT([date],sysutcdatetime()))");

            entity.HasOne(d => d.IdCooperativaNavigation).WithMany(p => p.MiembrosCooperativas)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Miembros_Cooperativas");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.MiembrosCooperativas)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Miembros_Usuarios");
        });

        modelBuilder.Entity<MovimientosReciclaje>(entity =>
        {
            entity.HasKey(e => e.IdMovimiento).HasName("PK__Movimien__881A6AE074162A3A");

            entity.Property(e => e.FechaMovimiento).HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.IdCentroNavigation).WithMany(p => p.MovimientosReciclajes).HasConstraintName("FK_Movimientos_Centros");

            entity.HasOne(d => d.IdIntercambioNavigation).WithMany(p => p.MovimientosReciclajes).HasConstraintName("FK_Movimientos_Intercambios");

            entity.HasOne(d => d.IdMaterialNavigation).WithMany(p => p.MovimientosReciclajes)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Movimientos_Materiales");

            entity.HasOne(d => d.IdSolicitudNavigation).WithMany(p => p.MovimientosReciclajes).HasConstraintName("FK_Movimientos_Solicitudes");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.MovimientosReciclajes).HasConstraintName("FK_Movimientos_Usuarios");
        });

        modelBuilder.Entity<Oferta>(entity =>
        {
            entity.HasKey(e => e.IdOferta).HasName("PK__Ofertas__5420E1DA5B20695D");

            entity.Property(e => e.Estado).HasDefaultValue("Pendiente");
            entity.Property(e => e.FechaOferta).HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.IdPublicacionNavigation).WithMany(p => p.Oferta)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Ofertas_Publicaciones");

            entity.HasOne(d => d.IdUsuarioOfertanteNavigation).WithMany(p => p.Oferta)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Ofertas_Usuarios");
        });

        modelBuilder.Entity<Publicacione>(entity =>
        {
            entity.HasKey(e => e.IdPublicacion).HasName("PK__Publicac__24F1B7D35021CF61");

            entity.Property(e => e.Estado).HasDefaultValue("Disponible");
            entity.Property(e => e.FechaPublicacion).HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.IdMaterialNavigation).WithMany(p => p.Publicaciones)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Publicaciones_Materiales");

            entity.HasOne(d => d.IdUnidadNavigation).WithMany(p => p.Publicaciones)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Publicaciones_Unidades");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.Publicaciones)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Publicaciones_Usuarios");
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(e => e.IdRol).HasName("PK__Roles__2A49584CD328E037");

            entity.Property(e => e.IdRol).ValueGeneratedOnAdd();
        });

        modelBuilder.Entity<SolicitudesRecoleccion>(entity =>
        {
            entity.HasKey(e => e.IdSolicitud).HasName("PK__Solicitu__36899CEFC3473F65");

            entity.Property(e => e.Estado).HasDefaultValue("Pendiente");
            entity.Property(e => e.FechaCreacion).HasDefaultValueSql("(sysutcdatetime())");

            entity.HasOne(d => d.IdCentroNavigation).WithMany(p => p.SolicitudesRecoleccions)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Solicitudes_Centros");

            entity.HasOne(d => d.IdMaterialNavigation).WithMany(p => p.SolicitudesRecoleccions)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Solicitudes_Materiales");

            entity.HasOne(d => d.IdUnidadNavigation).WithMany(p => p.SolicitudesRecoleccions)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Solicitudes_Unidades");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.SolicitudesRecoleccions)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Solicitudes_Usuarios");
        });

        modelBuilder.Entity<UnidadesMedidum>(entity =>
        {
            entity.HasKey(e => e.IdUnidad).HasName("PK__Unidades__437725E661242B7D");

            entity.Property(e => e.IdUnidad).ValueGeneratedOnAdd();
        });

        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.HasKey(e => e.IdUsuario).HasName("PK__Usuarios__5B65BF97EB6E86B3");

            entity.Property(e => e.Activo).HasDefaultValue(true, "DF_Usuarios_Activo");
            entity.Property(e => e.FechaRegistro).HasDefaultValueSql("(sysutcdatetime())", "DF_Usuarios_Fecha");

            entity.HasOne(d => d.IdRolNavigation).WithMany(p => p.Usuarios)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Usuarios_Roles");
        });

        modelBuilder.Entity<VwImpactoEstimado>(entity =>
        {
            entity.ToView("vw_ImpactoEstimado");
        });

        modelBuilder.Entity<VwReciclajeMensual>(entity =>
        {
            entity.ToView("vw_ReciclajeMensual");
        });

        modelBuilder.Entity<VwReciclajePorCentro>(entity =>
        {
            entity.ToView("vw_ReciclajePorCentro");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
