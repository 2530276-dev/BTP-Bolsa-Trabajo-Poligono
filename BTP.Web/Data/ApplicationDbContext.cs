using BTP.Web.Models;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BTP.Web.Data
{
    // IDataProtectionKeyContext: en Render las llaves de cifrado de las sesiones se guardan en la base
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>, IDataProtectionKeyContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Empresa> Empresas { get; set; } = null!;
        public DbSet<Categoria> Categorias { get; set; } = null!;
        public DbSet<Vacante> Vacantes { get; set; } = null!;
        public DbSet<Candidato> Candidatos { get; set; } = null!;
        public DbSet<Postulacion> Postulaciones { get; set; } = null!;
        public DbSet<TallerCursado> TalleresCursados { get; set; } = null!;
        public DbSet<Constancia> Constancias { get; set; } = null!;
        public DbSet<FotoPortafolio> FotosPortafolio { get; set; } = null!;
        public DbSet<Notificacion> Notificaciones { get; set; } = null!;

        // Entrevistas de trabajo y cola de envíos a la app COP
        public DbSet<Entrevista> Entrevistas { get; set; } = null!;
        public DbSet<EnvioCopPendiente> EnviosCopPendientes { get; set; } = null!;

        // Archivos privados guardados en la base (cuando "Archivos:Almacen" = "BaseDatos")
        public DbSet<ArchivoGuardado> ArchivosGuardados { get; set; } = null!;

        // Llaves de cifrado de cookies y enlaces de "olvidé mi contraseña"
        public DbSet<DataProtectionKey> DataProtectionKeys { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder builder)
        {
            // Configura primero las tablas de Identity (AspNetUsers, AspNetRoles...)
            base.OnModelCreating(builder);

            // Empresa 1 - 1 Usuario
            builder.Entity<Empresa>(entidad =>
            {
                entidad.HasIndex(e => e.UsuarioId).IsUnique();

                entidad.HasOne(e => e.Usuario)
                    .WithMany()
                    .HasForeignKey(e => e.UsuarioId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Candidato 1 - 1 Usuario
            builder.Entity<Candidato>(entidad =>
            {
                entidad.HasIndex(c => c.UsuarioId).IsUnique();

                entidad.HasOne(c => c.Usuario)
                    .WithMany()
                    .HasForeignKey(c => c.UsuarioId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Categoria 1 - N Vacantes
            builder.Entity<Categoria>(entidad =>
            {
                entidad.HasIndex(c => c.Nombre).IsUnique();
            });

            // BTP-RN-05: talleres cursados (un participante no repite el mismo taller)
            builder.Entity<TallerCursado>(entidad =>
            {
                entidad.HasIndex(t => new { t.CandidatoId, t.CategoriaId }).IsUnique();

                entidad.HasOne(t => t.Candidato)
                    .WithMany(c => c.TalleresCursados)
                    .HasForeignKey(t => t.CandidatoId)
                    .OnDelete(DeleteBehavior.Cascade);

                entidad.HasOne(t => t.Categoria)
                    .WithMany(c => c.Participantes)
                    .HasForeignKey(t => t.CategoriaId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // BTP-RN-06: constancias (se borran con el participante; el taller no se puede borrar si tiene constancias)
            builder.Entity<Constancia>(entidad =>
            {
                entidad.HasIndex(c => c.Estatus);

                entidad.HasOne(c => c.Candidato)
                    .WithMany(c => c.Constancias)
                    .HasForeignKey(c => c.CandidatoId)
                    .OnDelete(DeleteBehavior.Cascade);

                entidad.HasOne(c => c.Categoria)
                    .WithMany()
                    .HasForeignKey(c => c.CategoriaId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // BTP-RN-07: portafolio de fotos
            builder.Entity<FotoPortafolio>(entidad =>
            {
                entidad.HasOne(f => f.Candidato)
                    .WithMany(c => c.Fotos)
                    .HasForeignKey(f => f.CandidatoId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Un archivo por carpeta y nombre
            builder.Entity<ArchivoGuardado>(entidad =>
            {
                entidad.HasIndex(a => new { a.Carpeta, a.Nombre }).IsUnique();
            });

            // Notificaciones de la campanita (se borran junto con el usuario)
            builder.Entity<Notificacion>(entidad =>
            {
                entidad.HasIndex(n => new { n.UsuarioId, n.Leida });

                entidad.HasOne(n => n.Usuario)
                    .WithMany()
                    .HasForeignKey(n => n.UsuarioId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Empresa 1 - N Vacantes (al borrar la empresa se borran sus vacantes)
            builder.Entity<Vacante>(entidad =>
            {
                entidad.HasOne(v => v.Empresa)
                    .WithMany(e => e.Vacantes)
                    .HasForeignKey(v => v.EmpresaId)
                    .OnDelete(DeleteBehavior.Cascade);

                entidad.HasOne(v => v.Categoria)
                    .WithMany(c => c.Vacantes)
                    .HasForeignKey(v => v.CategoriaId)
                    .IsRequired()
                    .OnDelete(DeleteBehavior.Restrict);

                entidad.HasIndex(v => v.Estatus);
            });

            // Vacante 1 - N Postulaciones y Candidato 1 - N Postulaciones
            builder.Entity<Postulacion>(entidad =>
            {
                // Un candidato solo puede postularse una vez a la misma vacante
                entidad.HasIndex(p => new { p.VacanteId, p.CandidatoId }).IsUnique();

                entidad.HasOne(p => p.Vacante)
                    .WithMany(v => v.Postulaciones)
                    .HasForeignKey(p => p.VacanteId)
                    .OnDelete(DeleteBehavior.Cascade);

                entidad.HasOne(p => p.Candidato)
                    .WithMany(c => c.Postulaciones)
                    .HasForeignKey(p => p.CandidatoId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Postulación 1 - N Entrevistas (se borran con la postulación)
            builder.Entity<Entrevista>(entidad =>
            {
                entidad.HasIndex(e => e.PostulacionId);

                entidad.HasOne(e => e.Postulacion)
                    .WithMany(p => p.Entrevistas)
                    .HasForeignKey(e => e.PostulacionId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Cola de envíos a COP: se busca por la hora del próximo intento
            builder.Entity<EnvioCopPendiente>(entidad =>
            {
                entidad.HasIndex(e => e.ProximoIntentoUtc);
                entidad.HasIndex(e => e.EntrevistaId);
            });
        }
    }
}
