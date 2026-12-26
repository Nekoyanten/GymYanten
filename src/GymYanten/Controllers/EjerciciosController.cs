using GymYanten.Data;
using GymYanten.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GymYanten.Controllers;

[Authorize(Roles = Roles.Equipo)]
public class EjerciciosController(ApplicationDbContext db) : Controller
{
    [AllowAnonymous]
    public async Task<IActionResult> Index(string? buscar, GrupoMuscular? grupo)
    {
        var consulta = db.Ejercicios.AsNoTracking().Where(e => e.Activo);
        if (!string.IsNullOrWhiteSpace(buscar))
        {
            consulta = consulta.Where(e => EF.Functions.Collate(e.Nombre, "Latin1_General_CI_AI").Contains(buscar.Trim())); // sin distinguir tildes
        }
        if (grupo is not null)
        {
            consulta = consulta.Where(e => e.GrupoMuscular == grupo);
        }
        (ViewBag.Buscar, ViewBag.Grupo) = (buscar, grupo);
        return View(await consulta.OrderBy(e => e.Nombre).ToListAsync());
    }

    public IActionResult Crear() => View("Formulario", new EjercicioFormulario());

    [HttpPost]
    public Task<IActionResult> Crear(EjercicioFormulario datos) => Guardar(new Ejercicio(), datos);

    public async Task<IActionResult> Editar(int id)
    {
        if (await db.Ejercicios.FindAsync(id) is not { } e)
        {
            return NotFound();
        }
        ViewBag.Id = id;
        return View("Formulario", new EjercicioFormulario { Nombre = e.Nombre, Descripcion = e.Descripcion, GrupoMuscular = e.GrupoMuscular, RequiereEquipo = e.RequiereEquipo });
    }

    [HttpPost]
    public async Task<IActionResult> Editar(int id, EjercicioFormulario datos) =>
        await db.Ejercicios.FindAsync(id) is { } ejercicio ? await Guardar(ejercicio, datos) : NotFound();

    /// <summary>No se borra: el historial de los clientes lo sigue necesitando.</summary>
    [HttpPost]
    public async Task<IActionResult> Archivar(int id)
    {
        if (await db.Ejercicios.FindAsync(id) is not { } ejercicio)
        {
            return NotFound();
        }
        ejercicio.Activo = false;
        await db.SaveChangesAsync();
        TempData["Aviso"] = $"{ejercicio.Nombre} quedó archivado.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> Guardar(Ejercicio ejercicio, EjercicioFormulario datos)
    {
        if (ModelState.IsValid && await db.Ejercicios.AnyAsync(e => e.Nombre == datos.Nombre && e.Id != ejercicio.Id))
        {
            ModelState.AddModelError(nameof(datos.Nombre), "Ya existe un ejercicio con ese nombre. Puede estar archivado.");
        }
        if (!ModelState.IsValid)
        {
            ViewBag.Id = ejercicio.Id == 0 ? (int?)null : ejercicio.Id;
            return View("Formulario", datos);
        }
        (ejercicio.Nombre, ejercicio.Descripcion, ejercicio.GrupoMuscular, ejercicio.RequiereEquipo) = (datos.Nombre, datos.Descripcion, datos.GrupoMuscular!.Value, datos.RequiereEquipo);
        db.Update(ejercicio);
        await db.SaveChangesAsync();
        TempData["Aviso"] = $"{ejercicio.Nombre} quedó guardado.";
        return RedirectToAction(nameof(Index));
    }
}
