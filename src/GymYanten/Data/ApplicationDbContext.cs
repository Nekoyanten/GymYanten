using GymYanten.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace GymYanten.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Ejercicio> Ejercicios { get; set; }
    public DbSet<Rutina> Rutinas { get; set; }
    public DbSet<RutinaEjercicio> RutinaEjercicios { get; set; }
    public DbSet<Asignacion> Asignaciones { get; set; }
    public DbSet<ProgresoEntrenamiento> Progresos { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Ejercicio>().HasIndex(e => e.Nombre).IsUnique();
        builder.Entity<Rutina>().HasOne(r => r.Entrenador).WithMany().OnDelete(DeleteBehavior.Restrict);

        builder.Entity<RutinaEjercicio>(tabla =>
        {
            tabla.HasIndex(r => new { r.RutinaId, r.EjercicioId }).IsUnique();
            tabla.HasOne(r => r.Ejercicio).WithMany().OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Asignacion>().HasKey(a => new { a.RutinaId, a.ClienteId });

        builder.Entity<ProgresoEntrenamiento>(tabla =>
        {
            tabla.HasIndex(p => new { p.ClienteId, p.Fecha });
            tabla.HasOne(p => p.Cliente).WithMany(u => u.Progresos).OnDelete(DeleteBehavior.Restrict);
            tabla.HasOne(p => p.Rutina).WithMany(r => r.Progresos).OnDelete(DeleteBehavior.Restrict);
            tabla.HasOne(p => p.Ejercicio).WithMany(e => e.Progresos).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
