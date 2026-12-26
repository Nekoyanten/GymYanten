using System.Security.Claims;
using GymYanten.Data;
using GymYanten.Models;
using Microsoft.EntityFrameworkCore;

namespace GymYanten.Servicios;

/// <summary>Quién puede ver qué. Todas las páginas preguntan aquí, para que la regla exista una sola vez.</summary>
public class Acceso(ApplicationDbContext db, IHttpContextAccessor contexto)
{
    private ClaimsPrincipal Usuario => contexto.HttpContext!.User;
    public string MiId => Usuario.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    public bool EsAdministrador => Usuario.IsInRole(Roles.Administrador);
    public bool EsEntrenador => Usuario.IsInRole(Roles.Entrenador);

    /// <summary>La administración ve todas las rutinas, cada entrenador las suyas y cada cliente las que tiene asignadas.</summary>
    public IQueryable<Rutina> Rutinas()
    {
        var yo = MiId;
        if (EsAdministrador)
        {
            return db.Rutinas;
        }
        return EsEntrenador ? db.Rutinas.Where(r => r.EntrenadorId == yo) : db.Rutinas.Where(r => r.Asignaciones.Any(a => a.ClienteId == yo));
    }

    /// <summary>Clientes activos que acompaña quien pregunta.</summary>
    public IQueryable<ApplicationUser> Clientes()
    {
        var yo = MiId;
        var clientes = ClientesActivos();
        return EsAdministrador ? clientes : clientes.Where(c => db.Asignaciones.Any(a => a.ClienteId == c.Id && a.Rutina!.EntrenadorId == yo));
    }

    public IQueryable<ApplicationUser> ClientesActivos() =>
        from usuario in db.Users
        join lazo in db.UserRoles on usuario.Id equals lazo.UserId
        join rol in db.Roles on lazo.RoleId equals rol.Id
        where rol.Name == Roles.Cliente && usuario.Activo
        select usuario;

    /// <summary>La persona, solo si quien pregunta es ella misma o quien la acompaña.</summary>
    public async Task<ApplicationUser?> Persona(string? id)
    {
        if (string.IsNullOrEmpty(id) || id == MiId)
        {
            return await db.Users.FindAsync(MiId);
        }
        return EsAdministrador || EsEntrenador ? await Clientes().FirstOrDefaultAsync(c => c.Id == id) : null;
    }
}
