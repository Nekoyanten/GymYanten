using GymYanten.Data;
using GymYanten.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GymYanten.Controllers;

[Authorize(Roles = Roles.Administrador)]
public class AdminController(ApplicationDbContext db, UserManager<ApplicationUser> usuarios, ILogger<AdminController> registro) : Controller
{
    public async Task<IActionResult> Index(string? buscar, bool inactivos = false)
    {
        var consulta = db.Users.AsNoTracking().Where(u => u.Activo != inactivos);
        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var texto = buscar.Trim();
            consulta = consulta.Where(u => EF.Functions.Collate(u.Nombre + " " + u.Apellido + " " + u.Email, "Latin1_General_CI_AI").Contains(texto));
        }
        var filas = await consulta.OrderBy(u => u.Nombre).ThenBy(u => u.Apellido).Select(u => new UsuarioFila(u.Id, u.Nombre + " " + u.Apellido, u.Email!, u.Telefono,
            (from lazo in db.UserRoles join rol in db.Roles on lazo.RoleId equals rol.Id where lazo.UserId == u.Id select rol.Name).FirstOrDefault() ?? "Sin rol", u.FechaRegistro, u.Activo)).ToListAsync();
        return View(new PaginaUsuarios(buscar, inactivos, filas));
    }

    public IActionResult Crear() => View(new CuentaNuevaFormulario());

    [HttpPost]
    public async Task<IActionResult> Crear(CuentaNuevaFormulario datos)
    {
        RevisarRol(datos.Rol);
        if (ModelState.IsValid)
        {
            var persona = new ApplicationUser { UserName = datos.Email, Email = datos.Email, Nombre = datos.Nombre, Apellido = datos.Apellido, Telefono = datos.Telefono };
            var resultado = await usuarios.CreateAsync(persona, datos.Password);
            if (resultado.Succeeded)
            {
                await usuarios.AddToRoleAsync(persona, datos.Rol);
                Anotar("creó", persona);
                TempData["Aviso"] = $"{persona.NombreCompleto} ya puede entrar.";
                return RedirectToAction(nameof(Index));
            }
            this.Agregar(resultado);
        }
        return View(datos);
    }

    public async Task<IActionResult> Editar(string id)
    {
        if (await Otra(id) is not { } persona)
        {
            return NotFound();
        }
        ViewBag.Persona = persona;
        return View(new UsuarioFormulario { Nombre = persona.Nombre, Apellido = persona.Apellido, Telefono = persona.Telefono, Activo = persona.Activo, Rol = (await usuarios.GetRolesAsync(persona)).FirstOrDefault() ?? Roles.Cliente });
    }

    [HttpPost]
    public async Task<IActionResult> Editar(string id, UsuarioFormulario datos)
    {
        if (await Otra(id) is not { } persona)
        {
            return NotFound();
        }
        RevisarRol(datos.Rol);
        if (!ModelState.IsValid)
        {
            ViewBag.Persona = persona;
            return View(datos);
        }
        (persona.Nombre, persona.Apellido, persona.Telefono, persona.Activo) = (datos.Nombre, datos.Apellido, datos.Telefono, datos.Activo);
        await usuarios.UpdateAsync(persona);
        var actuales = await usuarios.GetRolesAsync(persona);
        if (!actuales.SequenceEqual([datos.Rol]))
        {
            await usuarios.RemoveFromRolesAsync(persona, actuales);
            await usuarios.AddToRoleAsync(persona, datos.Rol);
        }
        await usuarios.UpdateSecurityStampAsync(persona); // si estaba adentro, tendrá que volver a entrar
        Anotar("editó", persona);
        TempData["Aviso"] = $"{persona.NombreCompleto} quedó actualizado.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Clave(string id, string? nueva)
    {
        if (await Otra(id) is not { } persona)
        {
            return NotFound();
        }
        var resultado = await usuarios.ResetPasswordAsync(persona, await usuarios.GeneratePasswordResetTokenAsync(persona), nueva is { Length: <= 100 } ? nueva : "");
        if (resultado.Succeeded)
        {
            await usuarios.SetLockoutEndDateAsync(persona, null);
            Anotar("cambió la contraseña de", persona);
        }
        TempData["Aviso"] = resultado.Succeeded ? $"Contraseña de {persona.Nombre} cambiada. Sus sesiones se cerraron." : "No se cambió: usa entre 10 y 100 letras.";
        return RedirectToAction(nameof(Editar), new { id });
    }

    public async Task<IActionResult> Archivo() => View((
        await db.Ejercicios.AsNoTracking().Where(e => !e.Activo).OrderBy(e => e.Nombre).ToListAsync(),
        await db.Rutinas.AsNoTracking().Include(r => r.Entrenador).Where(r => !r.Activa).OrderBy(r => r.Nombre).ToListAsync()));

    [HttpPost]
    public async Task<IActionResult> RecuperarEjercicio(int id)
    {
        await db.Ejercicios.Where(e => e.Id == id).ExecuteUpdateAsync(e => e.SetProperty(x => x.Activo, true));
        TempData["Aviso"] = "Ejercicio recuperado.";
        return RedirectToAction(nameof(Archivo));
    }

    [HttpPost]
    public async Task<IActionResult> RecuperarRutina(int id)
    {
        await db.Rutinas.Where(r => r.Id == id).ExecuteUpdateAsync(r => r.SetProperty(x => x.Activa, true));
        TempData["Aviso"] = "Rutina recuperada.";
        return RedirectToAction(nameof(Archivo));
    }

    /// <summary>Nadie se edita a sí mismo desde aquí: así siempre queda al menos una cuenta de administración.</summary>
    private async Task<ApplicationUser?> Otra(string id) => id == usuarios.GetUserId(User) ? null : await usuarios.FindByIdAsync(id);

    private void RevisarRol(string rol)
    {
        if (!Roles.Todos.Contains(rol))
        {
            ModelState.AddModelError("Rol", "Elige un rol de la lista.");
        }
    }

    private void Anotar(string accion, ApplicationUser persona) => registro.LogInformation("Administración: {Admin} {Accion} {Persona}", usuarios.GetUserId(User), accion, persona.Id);
}
