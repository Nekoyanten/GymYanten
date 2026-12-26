using GymYanten.Data;
using GymYanten.Models;
using GymYanten.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GymYanten.Controllers;

[Authorize(Roles = Roles.Equipo)]
public class EquipoController(ApplicationDbContext db, Acceso acceso, Calendario calendario) : Controller
{
    private const int Semanas = 12;

    public async Task<IActionResult> Index()
    {
        var hoy = calendario.Hoy;
        var esteLunes = Estadisticas.Lunes(hoy);
        var desde = esteLunes.AddDays(-7 * (Semanas - 1));
        var clientes = await acceso.Clientes().AsNoTracking().OrderBy(c => c.Nombre).ToListAsync();
        var ids = acceso.Clientes().Select(c => c.Id);
        var ultimas = await db.Progresos.Where(p => ids.Contains(p.ClienteId)).GroupBy(p => p.ClienteId).Select(g => new { g.Key, Fecha = g.Max(p => p.Fecha) }).ToDictionaryAsync(g => g.Key, g => g.Fecha);
        // Una sesión es un día en que la persona entrenó, sin importar cuántos ejercicios hizo
        var sesiones = await db.Progresos.Where(p => ids.Contains(p.ClienteId) && p.Fecha >= desde && p.Fecha <= hoy).Select(p => new { p.ClienteId, p.Fecha }).Distinct().ToListAsync();
        var delMes = sesiones.Where(s => s.Fecha > hoy.AddDays(-28)).ToLookup(s => s.ClienteId);
        var porSemana = sesiones.ToLookup(s => Estadisticas.Lunes(s.Fecha));

        return View(new PaginaEquipo(
            clientes.Select(c =>
            {
                DateTime? ultima = ultimas.TryGetValue(c.Id, out var fecha) ? fecha : null;
                return new ClienteFila(c.Id, c.NombreCompleto, delMes[c.Id].Count(), ultima, ultima is null ? null : (hoy - ultima.Value.Date).Days);
            }).ToList(),
            porSemana[esteLunes].Select(s => s.ClienteId).Distinct().Count(),
            porSemana[esteLunes].Count(),
            new Grafica("Sesiones por semana", sesiones.Count == 0 ? [] : Enumerable.Range(0, Semanas).Select(i => desde.AddDays(7 * i))
                .Select(l => new PuntoGrafica(l.ToString("d MMM"), $"Semana del {l:d MMM}: {porSemana[l].Count()} sesiones de {porSemana[l].Select(s => s.ClienteId).Distinct().Count()} personas", porSemana[l].Count(), l)).ToList(), "")));
    }
}
