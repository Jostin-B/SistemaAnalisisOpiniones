#nullable disable
using Microsoft.EntityFrameworkCore;

namespace SistemaAnalisisOpiniones.Data.Models;

public partial class SistemaAnalisisOpinionesContext : DbContext
{
    public SistemaAnalisisOpinionesContext(DbContextOptions<SistemaAnalisisOpinionesContext> options) : base(options)
    {
    }

    public virtual DbSet<Categorium> Categoria { get; set; }
    public virtual DbSet<Clasificacion> Clasificacions { get; set; }
    public virtual DbSet<Cliente> Clientes { get; set; }
    public virtual DbSet<ComentariosSociale> ComentariosSociales { get; set; }
    public virtual DbSet<Encuesta> Encuestas { get; set; }
    public virtual DbSet<FuenteDato> FuenteDatos { get; set; }
    public virtual DbSet<Opinione> Opiniones { get; set; }
    public virtual DbSet<Producto> Productos { get; set; }
    public virtual DbSet<ResenasWeb> ResenasWebs { get; set; }
    public virtual DbSet<TipoFuente> TipoFuentes { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Categorium>(entity =>
        {
            entity.HasKey(e => e.IdCategoria).HasName("pk_categoria");
            entity.ToTable("categoria");
            entity.HasIndex(e => e.NombreCategoria, "uq_categoria_nombre").IsUnique();
            entity.Property(e => e.IdCategoria).HasColumnName("id_categoria");
            entity.Property(e => e.NombreCategoria).IsRequired().HasMaxLength(100).IsUnicode(false)
                .HasColumnName("nombre_categoria");
        });
        modelBuilder.Entity<Clasificacion>(entity =>
        {
            entity.HasKey(e => e.IdClasificacion).HasName("pk_clasificacion");
            entity.ToTable("clasificacion");
            entity.HasIndex(e => e.NombreClasificacion, "uq_clasificacion_nombre").IsUnique();
            entity.Property(e => e.IdClasificacion).HasColumnName("id_clasificacion");
            entity.Property(e => e.NombreClasificacion).IsRequired().HasMaxLength(50).IsUnicode(false)
                .HasColumnName("nombre_clasificacion");
        });
        modelBuilder.Entity<Cliente>(entity =>
        {
            entity.HasKey(e => e.IdCliente).HasName("pk_cliente");
            entity.ToTable("cliente");
            entity.HasIndex(e => e.Email, "uq_cliente_email").IsUnique();
            entity.Property(e => e.IdCliente).HasColumnName("id_cliente");
            entity.Property(e => e.Email).HasMaxLength(150).IsUnicode(false).HasColumnName("email");
            entity.Property(e => e.Nombre).IsRequired().HasMaxLength(150).IsUnicode(false).HasColumnName("nombre");
        });
        modelBuilder.Entity<ComentariosSociale>(entity =>
        {
            entity.HasKey(e => e.IdComment).HasName("pk_comentarios_sociales");
            entity.ToTable("comentarios_sociales");
            entity.Property(e => e.IdComment).HasMaxLength(20).IsUnicode(false).HasColumnName("id_comment");
            entity.Property(e => e.Comentario).IsRequired().IsUnicode(false).HasColumnName("comentario");
            entity.Property(e => e.Fecha).HasColumnName("fecha");
            entity.Property(e => e.FuenteOrigen).HasMaxLength(50).IsUnicode(false).HasColumnName("fuente_origen");
            entity.Property(e => e.IdClienteOrigen).HasMaxLength(30).IsUnicode(false).HasColumnName("id_cliente_origen");
            entity.Property(e => e.IdProductoOrigen).IsRequired().HasMaxLength(30).IsUnicode(false)
                .HasColumnName("id_producto_origen");
        });
        modelBuilder.Entity<Encuesta>(entity =>
        {
            entity.HasKey(e => e.IdEncuesta).HasName("pk_encuestas");
            entity.ToTable("encuestas");
            entity.Property(e => e.IdEncuesta).ValueGeneratedNever().HasColumnName("id_encuesta");
            entity.Property(e => e.ClasificacionOrigen).HasMaxLength(50).IsUnicode(false).HasColumnName(
                "clasificacion_origen");
            entity.Property(e => e.Comentario).IsRequired().IsUnicode(false).HasColumnName("comentario");
            entity.Property(e => e.Fecha).HasColumnName("fecha");
            entity.Property(e => e.FuenteOrigen).HasMaxLength(100).IsUnicode(false).HasColumnName("fuente_origen");
            entity.Property(e => e.IdClienteOrigen).HasMaxLength(30).IsUnicode(false).HasColumnName("id_cliente_origen");
            entity.Property(e => e.IdProductoOrigen).HasMaxLength(30).IsUnicode(false).HasColumnName("id_producto_origen");
            entity.Property(e => e.PuntajeSatisfaccion).HasColumnName("puntaje_satisfaccion");
        });
        modelBuilder.Entity<FuenteDato>(entity =>
        {
            entity.HasKey(e => e.IdFuente).HasName("pk_fuente_datos");
            entity.ToTable("fuente_datos");
            entity.Property(e => e.IdFuente).HasMaxLength(20).IsUnicode(false).HasColumnName("id_fuente");
            entity.Property(e => e.FechaCarga).HasColumnName("fecha_carga");
            entity.Property(e => e.IdTipoFuente).HasColumnName("id_tipo_fuente");
            entity.HasOne(d => d.IdTipoFuenteNavigation).WithMany(p => p.FuenteDatos).HasForeignKey(d => d.IdTipoFuente)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_fuente_tipo");
        });
        modelBuilder.Entity<Opinione>(entity =>
        {
            entity.HasKey(e => e.IdOpinion).HasName("pk_opiniones");
            entity.ToTable("opiniones");
            entity.HasIndex(e => e.IdComment, "uq_opinion_comment").IsUnique();
            entity.HasIndex(e => e.IdEncuesta, "uq_opinion_encuesta").IsUnique();
            entity.HasIndex(e => e.IdReview, "uq_opinion_review").IsUnique();
            entity.Property(e => e.IdOpinion).HasColumnName("id_opinion");
            entity.Property(e => e.Comentario).IsRequired().IsUnicode(false).HasColumnName("comentario");
            entity.Property(e => e.Fecha).HasColumnName("fecha");
            entity.Property(e => e.IdClasificacion).HasColumnName("id_clasificacion");
            entity.Property(e => e.IdCliente).HasColumnName("id_cliente");
            entity.Property(e => e.IdComment).HasMaxLength(20).IsUnicode(false).HasColumnName("id_comment");
            entity.Property(e => e.IdEncuesta).HasColumnName("id_encuesta");
            entity.Property(e => e.IdFuente).IsRequired().HasMaxLength(20).IsUnicode(false).HasColumnName("id_fuente");
            entity.Property(e => e.IdProducto).HasColumnName("id_producto");
            entity.Property(e => e.IdReview).HasMaxLength(20).IsUnicode(false).HasColumnName("id_review");
            entity.Property(e => e.PuntajeSatisfaccion).HasColumnName("puntaje_satisfaccion");
            entity.HasOne(d => d.IdClasificacionNavigation).WithMany(p => p.Opiniones).HasForeignKey(d => d.IdClasificacion)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_opinion_clasificacion");
            entity.HasOne(d => d.IdClienteNavigation).WithMany(p => p.Opiniones).HasForeignKey(d => d.IdCliente)
                .HasConstraintName("fk_opinion_cliente");
            entity.HasOne(d => d.IdCommentNavigation).WithOne(p => p.Opinione).HasForeignKey<Opinione>(d => d.IdComment)
                .HasConstraintName("fk_opinion_comment");
            entity.HasOne(d => d.IdEncuestaNavigation).WithOne(p => p.Opinione).HasForeignKey<Opinione>(d => d.IdEncuesta)
                .HasConstraintName("fk_opinion_encuesta");
            entity.HasOne(d => d.IdFuenteNavigation).WithMany(p => p.Opiniones).HasForeignKey(d => d.IdFuente)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_opinion_fuente");
            entity.HasOne(d => d.IdProductoNavigation).WithMany(p => p.Opiniones).HasForeignKey(d => d.IdProducto)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_opinion_producto");
            entity.HasOne(d => d.IdReviewNavigation).WithOne(p => p.Opinione).HasForeignKey<Opinione>(d => d.IdReview)
                .HasConstraintName("fk_opinion_review");
        });
        modelBuilder.Entity<Producto>(entity =>
        {
            entity.HasKey(e => e.IdProducto).HasName("pk_productos");
            entity.ToTable("productos");
            entity.Property(e => e.IdProducto).HasColumnName("id_producto");
            entity.Property(e => e.IdCategoria).HasColumnName("id_categoria");
            entity.Property(e => e.Nombre).IsRequired().HasMaxLength(150).IsUnicode(false).HasColumnName("nombre");
            entity.HasOne(d => d.IdCategoriaNavigation).WithMany(p => p.Productos).HasForeignKey(d => d.IdCategoria)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_producto_categoria");
        });
        modelBuilder.Entity<ResenasWeb>(entity =>
        {
            entity.HasKey(e => e.IdReview).HasName("pk_resenas_web");
            entity.ToTable("resenas_web");
            entity.Property(e => e.IdReview).HasMaxLength(20).IsUnicode(false).HasColumnName("id_review");
            entity.Property(e => e.Comentario).IsRequired().IsUnicode(false).HasColumnName("comentario");
            entity.Property(e => e.Fecha).HasColumnName("fecha");
            entity.Property(e => e.IdClienteOrigen).HasMaxLength(30).IsUnicode(false).HasColumnName("id_cliente_origen");
            entity.Property(e => e.IdProductoOrigen).HasMaxLength(30).IsUnicode(false).HasColumnName("id_producto_origen");
            entity.Property(e => e.Rating).HasColumnName("rating");
        });
        modelBuilder.Entity<TipoFuente>(entity =>
        {
            entity.HasKey(e => e.IdTipoFuente).HasName("pk_tipo_fuente");
            entity.ToTable("tipo_fuente");
            entity.HasIndex(e => e.NombreTipoFuente, "uq_tipo_fuente_nombre").IsUnique();
            entity.Property(e => e.IdTipoFuente).HasColumnName("id_tipo_fuente");
            entity.Property(e => e.NombreTipoFuente).IsRequired().HasMaxLength(100).IsUnicode(false)
                .HasColumnName("nombre_tipo_fuente");
        });
        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
