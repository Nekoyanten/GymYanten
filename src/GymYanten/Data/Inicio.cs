using GymYanten.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GymYanten.Data;

/// <summary>Prepara la base de datos al arrancar. Se puede repetir: solo hace lo que falte.</summary>
public static class Inicio
{
    public static async Task Preparar(IServiceProvider servicios)
    {
        var db = servicios.GetRequiredService<ApplicationDbContext>();
        var usuarios = servicios.GetRequiredService<UserManager<ApplicationUser>>();
        var roles = servicios.GetRequiredService<RoleManager<IdentityRole>>();
        var configuracion = servicios.GetRequiredService<IConfiguration>();
        var registro = servicios.GetRequiredService<ILogger<ApplicationDbContext>>();

        await db.Database.MigrateAsync();
        foreach (var rol in Roles.Todos)
        {
            if (!await roles.RoleExistsAsync(rol))
            {
                Exigir(await roles.CreateAsync(new IdentityRole(rol)));
            }
        }

        // La clave de administración llega por configuración (user-secrets o variables de entorno), nunca desde el código
        if (configuracion["Admin:Correo"] is { Length: > 0 } correo)
        {
            if (await usuarios.FindByEmailAsync(correo) is null)
            {
                await Crear(usuarios, "Admin", "GymYanten", correo, configuracion["Admin:Clave"] ?? "", Roles.Administrador);
                registro.LogInformation("Cuenta de administración creada.");
            }
        }
        else if ((await usuarios.GetUsersInRoleAsync(Roles.Administrador)).Count == 0)
        {
            registro.LogWarning("No hay cuenta de administración. Configura Admin:Correo y Admin:Clave; el README explica cómo.");
        }

        if (configuracion["Demo:Clave"] is { Length: > 0 } clave && !await db.Rutinas.AnyAsync())
        {
            await Demostracion.Cargar(db, usuarios, clave);
            registro.LogInformation("Datos de demostración cargados: laura@example.com (entrenadora) y diana@example.com (cliente).");
        }
    }

    public static async Task<ApplicationUser> Crear(UserManager<ApplicationUser> usuarios, string nombre, string apellido, string correo, string clave, string rol)
    {
        var usuario = new ApplicationUser { UserName = correo, Email = correo, Nombre = nombre, Apellido = apellido };
        Exigir(await usuarios.CreateAsync(usuario, clave));
        Exigir(await usuarios.AddToRoleAsync(usuario, rol));

        return usuario;
    }

    private static void Exigir(IdentityResult resultado)
    {
        if (!resultado.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", resultado.Errors.Select(e => e.Description)));
        }
    }
}
