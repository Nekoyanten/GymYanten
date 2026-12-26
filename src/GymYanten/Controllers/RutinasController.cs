using GymYanten.Data;
using GymYanten.Models;
using GymYanten.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GymYanten.Controllers;

public class RutinasController(ApplicationDbContext db, Acceso acceso) : Controller
{
    public async Task<IActionResult> Index() => View(await acceso.Rutinas().AsNoTracking().Where(r => r.Activa)
        .Include(r => r.Entrenador).Include(r => r.Ejercicios).ThenInclude(e => e.Ejercicio).Include(r => r.Asignaciones)
        .OrderByDescending(r => r.FechaCreacion).ThenBy(r => r.Nombre).AsSplitQuery().ToListAsync());

    public async Task<IActionResult> Detalles(int id)
    {
        var rutina = await acceso.Rutinas().AsNoTracking().AsSplitQuery().Include(r => r.Entrenador)
            .Include(r => r.Ejercicios.OrderBy(e => e.Orden)).ThenInclude(e => e.Ejercicio)
            .Include(r => r.Asignaciones).ThenInclude(a => a.Cliente).FirstOrDefaultAsync(r => r.Id == id);
        if (rutina is null)
        {
            return NotFound();
        }
        var puedeEditar = acceso.EsAdministrador || acceso.EsEntrenador;
        List<ApplicationUser> sinAsignar = puedeEditar
            ? await acceso.ClientesActivos().Where(c => !db.Asignaciones.Any(a => a.RutinaId == id && a.ClienteId == c.Id)).OrderBy(c => c.Nombre).ToListAsync()
            : [];
        return View(new PaginaRutina(rutina, puedeEditar, sinAsignar));
    }

    [Authorize(Roles = Roles.Equipo)]
    public Task<IActionResult> Crear() => Formulario(null, new RutinaFormulario());

    [HttpPost, Authorize(Roles = Roles.Equipo)]
    public Task<IActionResult> Crear(RutinaFormulario datos) => Guardar(new Rutina { EntrenadorId = acceso.MiId }, datos);

    [Authorize(Roles = Roles.Equipo)]
    public async Task<IActionResult> Editar(int id)
    {
        if (await Buscar(id) is not { } r)
        {
            return NotFound();
        }
        return await Formulario(id, new RutinaFormulario
        {
            Nombre = r.Nombre, Descripcion = r.Descripcion, Nivel = r.Nivel, DuracionEstimadaMinutos = r.DuracionEstimadaMinutos,
            Ejercicios = r.Ejercicios.OrderBy(e => e.Orden).Select(e => new RutinaFormulario.Renglon { EjercicioId = e.EjercicioId, Series = e.Series, Repeticiones = e.Repeticiones, DescansoSegundos = e.DescansoSegundos }).ToList(),
        });
    }

    [HttpPost, Authorize(Roles = Roles.Equipo)]
    public async Task<IActionResult> Editar(int id, RutinaFormulario datos) => await Buscar(id) is { } rutina ? await Guardar(rutina, datos) : NotFound();

    [HttpPost, Authorize(Roles = Roles.Equipo)]
    public async Task<IActionResult> Archivar(int id)
    {
        if (await Buscar(id) is not { } rutina)
        {
            return NotFound();
        }
        rutina.Activa = false;
        await db.SaveChangesAsync();
        TempData["Aviso"] = $"{rutina.Nombre} quedó archivada. El historial se conserva.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, Authorize(Roles = Roles.Equipo)]
    public async Task<IActionResult> Asignar(int id, string clienteId)
    {
        if (await Buscar(id) is not { } rutina || await acceso.ClientesActivos().FirstOrDefaultAsync(c => c.Id == clienteId) is not { } cliente)
        {
            return NotFound();
        }
        if (!await db.Asignaciones.AnyAsync(a => a.RutinaId == id && a.ClienteId == clienteId))
        {
            db.Add(new Asignacion { RutinaId = id, ClienteId = clienteId });
            await db.SaveChangesAsync();
        }
        TempData["Aviso"] = $"{cliente.Nombre} ya puede entrenar con {rutina.Nombre}.";
        return RedirectToAction(nameof(Detalles), new { id });
    }

    [HttpPost, Authorize(Roles = Roles.Equipo)]
    public async Task<IActionResult> Quitar(int id, string clienteId)
    {
        if (await Buscar(id) is null)
        {
            return NotFound();
        }
        await db.Asignaciones.Where(a => a.RutinaId == id && a.ClienteId == clienteId).ExecuteDeleteAsync();
        TempData["Aviso"] = "Asignación quitada. Su historial se conserva.";
        return RedirectToAction(nameof(Detalles), new { id });
    }

    private Task<Rutina?> Buscar(int id) => acceso.Rutinas().Include(r => r.Ejercicios).FirstOrDefaultAsync(r => r.Id == id);

    private async Task<IActionResult> Guardar(Rutina rutina, RutinaFormulario datos)
    {
        // Un renglón vacío no cuenta, así que tampoco se le piden series ni repeticiones
        for (var i = 0; i < datos.Ejercicios.Count; i++)
        {
            if (datos.Ejercicios[i].EjercicioId is null)
            {
                foreach (var clave in ModelState.Keys.Where(k => k.StartsWith($"Ejercicios[{i}].")).ToList())
                {
                    ModelState.Remove(clave);
                }
            }
        }
        var renglones = datos.Ejercicios.Where(e => e.EjercicioId is not null).ToList();
        var ids = renglones.Select(e => e.EjercicioId!.Value).ToList();
        if (ids.Count == 0)
        {
            ModelState.AddModelError("", "Agrega al menos un ejercicio.");
        }
        if (ids.Distinct().Count() != ids.Count)
        {
            ModelState.AddModelError("", "Hay un ejercicio repetido.");
        }
        else if (await db.Ejercicios.CountAsync(e => ids.Contains(e.Id)) != ids.Count)
        {
            ModelState.AddModelError("", "Uno de los ejercicios ya no existe.");
        }
        if (!ModelState.IsValid)
        {
            return await Formulario(rutina.Id == 0 ? null : rutina.Id, datos);
        }

        (rutina.Nombre, rutina.Descripcion, rutina.Nivel, rutina.DuracionEstimadaMinutos) = (datos.Nombre, datos.Descripcion, datos.Nivel, datos.DuracionEstimadaMinutos);
        rutina.Ejercicios.RemoveAll(e => !ids.Contains(e.EjercicioId));
        foreach (var (renglon, orden) in renglones.Select((r, i) => (r, i)))
        {
            var ejercicio = rutina.Ejercicios.Find(e => e.EjercicioId == renglon.EjercicioId);
            if (ejercicio is null)
            {
                rutina.Ejercicios.Add(ejercicio = new RutinaEjercicio { EjercicioId = renglon.EjercicioId!.Value });
            }
            (ejercicio.Orden, ejercicio.Series, ejercicio.Repeticiones, ejercicio.DescansoSegundos) = (orden, renglon.Series, renglon.Repeticiones, renglon.DescansoSegundos);
        }
        if (rutina.Id == 0)
        {
            db.Add(rutina);
        }
        await db.SaveChangesAsync();
        TempData["Aviso"] = $"{rutina.Nombre} quedó guardada.";
        return RedirectToAction(nameof(Detalles), new { id = rutina.Id });
    }

    private async Task<IActionResult> Formulario(int? id, RutinaFormulario datos)
    {
        var usados = datos.Ejercicios.Select(e => e.EjercicioId).ToList();
        var catalogo = await db.Ejercicios.AsNoTracking().Where(e => e.Activo || usados.Contains(e.Id)).OrderBy(e => e.Nombre).ToListAsync();
        while (datos.Ejercicios.Count < 20 && (datos.Ejercicios.Count < 5 || datos.Ejercicios[^1].EjercicioId is not null || datos.Ejercicios[^2].EjercicioId is not null))
        {
            datos.Ejercicios.Add(new RutinaFormulario.Renglon());
        }
        return View("Formulario", new PaginaFormularioRutina(id, datos, catalogo));
    }
}
