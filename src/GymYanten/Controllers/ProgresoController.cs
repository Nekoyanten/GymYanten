using System.Data;
using System.Globalization;
using System.Text;
using GymYanten.Data;
using GymYanten.Models;
using GymYanten.Servicios;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GymYanten.Controllers;

public class ProgresoController(ApplicationDbContext db, Acceso acceso, Calendario calendario) : Controller
{
    private const int SesionesPorPagina = 15;
    public static readonly (int Semanas, string Texto)[] Periodos = [(4, "4 semanas"), (12, "12 semanas"), (26, "6 meses"), (52, "Un año")];

    /// <summary>El tablero. Sin id es el propio; con id, el de un cliente que se acompaña.</summary>
    public async Task<IActionResult> Index(string? id, int semanas = 12, int? ejercicio = null)
    {
        if (await acceso.Persona(id) is not { } persona)
        {
            return NotFound();
        }
        semanas = Periodos.Any(p => p.Semanas == semanas) ? semanas : 12;
        var hoy = calendario.Hoy;
        var registros = await db.Progresos.AsNoTracking().Include(p => p.Ejercicio).Where(p => p.ClienteId == persona.Id).ToListAsync();
        var resumen = Estadisticas.Resumir(registros, hoy, semanas);
        var marcas = Estadisticas.Marcas(registros, hoy);

        // Si no se eligió ejercicio, se muestra el que más se ha practicado
        if (marcas.All(m => m.EjercicioId != ejercicio))
        {
            ejercicio = registros.Where(p => p.PesoUsadoKg > 0).GroupBy(p => p.EjercicioId).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).FirstOrDefault()?.Key;
        }
        var desde = resumen.Semanas[0].Lunes;
        var elegidos = registros.Where(p => p.EjercicioId == ejercicio && p.PesoUsadoKg > 0 && p.Fecha >= desde && p.Fecha <= hoy).ToList();
        // Con series de más de 12 repeticiones la fuerza estimada no sirve; ahí se muestra el peso
        var enPeso = elegidos.All(p => Estadisticas.FuerzaEstimada(p.PesoUsadoKg, p.Repeticiones) is null);
        var puntos = elegidos.GroupBy(p => p.Fecha.Date).OrderBy(g => g.Key)
            .Select(g => (Mejor: g.MaxBy(p => Valor(p) ?? 0)!, Fecha: g.Key)).Where(x => Valor(x.Mejor) is not null)
            .Select(x => new PuntoGrafica(x.Fecha.ToString("d MMM"), $"{x.Fecha.Dia()}: {x.Mejor.SeriesRealizadas} × {x.Mejor.Repeticiones} con {x.Mejor.PesoUsadoKg!.Value.Kilos()}", (double)Valor(x.Mejor)!, x.Fecha)).ToList();
        decimal? Valor(ProgresoEntrenamiento p) => enPeso ? p.PesoUsadoKg : Estadisticas.FuerzaEstimada(p.PesoUsadoKg, p.Repeticiones);

        return View(new PaginaProgreso(persona, persona.Id == acceso.MiId, semanas, resumen, marcas, ejercicio,
            new Grafica("Kilos movidos por semana", resumen.Volumen == 0 ? [] : resumen.Semanas.Select(s => new PuntoGrafica(s.Lunes.ToString("d MMM"), $"Semana del {s.Lunes:d MMM}: {s.Volumen.Kilos()}, {s.Sesiones} {(s.Sesiones == 1 ? "sesión" : "sesiones")}", (double)s.Volumen, s.Lunes)).ToList(), "kg", Vacia: "No hay entrenamientos con peso en este período."),
            ejercicio is null ? null : new Grafica(marcas.First(m => m.EjercicioId == ejercicio).Ejercicio, puntos, "kg", Linea: true, Vacia: "No lo practicaste en este período."), enPeso));
    }

    public async Task<IActionResult> Historial(string? id, int pagina = 1)
    {
        if (await acceso.Persona(id) is not { } persona)
        {
            return NotFound();
        }
        pagina = Math.Clamp(pagina, 1, 10_000);
        var claves = await db.Progresos.Where(p => p.ClienteId == persona.Id).Select(p => new { p.Fecha, p.RutinaId }).Distinct()
            .OrderByDescending(p => p.Fecha).ThenBy(p => p.RutinaId).Skip((pagina - 1) * SesionesPorPagina).Take(SesionesPorPagina + 1).ToListAsync();
        var visibles = claves.Take(SesionesPorPagina).ToList();
        List<Sesion> sesiones = [];
        if (visibles.Count > 0)
        {
            var (primera, ultima) = (visibles[^1].Fecha, visibles[0].Fecha);
            var registros = await db.Progresos.AsNoTracking().Include(p => p.Ejercicio).Include(p => p.Rutina).Where(p => p.ClienteId == persona.Id && p.Fecha >= primera && p.Fecha <= ultima).OrderBy(p => p.Id).ToListAsync();
            var grupos = registros.ToLookup(p => new { p.Fecha, p.RutinaId });
            sesiones = visibles.Select(v => new Sesion(v.Fecha, v.RutinaId, grupos[v].First().Rutina!.Nombre, grupos[v].ToList())).ToList();
        }
        return View(new PaginaHistorial(persona, persona.Id == acceso.MiId, sesiones, pagina, claves.Count > SesionesPorPagina));
    }

    /// <summary>Los datos de la persona para abrirlos en Excel.</summary>
    public async Task<IActionResult> Exportar(string? id)
    {
        if (await acceso.Persona(id) is not { } persona)
        {
            return NotFound();
        }
        var registros = await db.Progresos.AsNoTracking().Include(p => p.Ejercicio).Include(p => p.Rutina).Where(p => p.ClienteId == persona.Id).OrderBy(p => p.Fecha).ThenBy(p => p.Id).ToListAsync();
        var csv = new StringBuilder("Fecha;Rutina;Ejercicio;Grupo muscular;Series;Repeticiones;Peso (kg);Fuerza estimada (kg);Notas\r\n");
        foreach (var p in registros)
        {
            csv.AppendJoin(';', p.Fecha.ToString("yyyy-MM-dd"), Celda(p.Rutina!.Nombre), Celda(p.Ejercicio!.Nombre), p.Ejercicio.GrupoMuscular.Texto(), p.SeriesRealizadas, p.Repeticiones,
                Numero(p.PesoUsadoKg), Numero(Estadisticas.FuerzaEstimada(p.PesoUsadoKg, p.Repeticiones)), Celda(p.Notas)).Append("\r\n");
        }
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray(), "text/csv", $"progreso-{calendario.Hoy:yyyy-MM-dd}.csv");

        static string Numero(decimal? valor) => valor?.ToString("0.##", CultureInfo.GetCultureInfo("es-CO")) ?? "";
        // El apóstrofo evita que Excel ejecute como fórmula un texto que empiece por =, +, - o @
        static string Celda(string? texto) => string.IsNullOrEmpty(texto) ? "" : $"\"{("=+-@\t\r".Contains(texto[0]) ? "'" : "")}{texto.Replace("\"", "\"\"")}\"";
    }

    /// <summary>Registrar una sesión o corregirla: es el mismo formulario.</summary>
    public async Task<IActionResult> Entrenar(int id, DateTime? fecha)
    {
        var dia = (fecha ?? calendario.Hoy).Date;
        return await BuscarRutina(id) is { } rutina ? View(await Sesion(rutina, dia, null)) : NotFound();
    }

    [HttpPost]
    public async Task<IActionResult> Entrenar(int id, SesionFormulario datos, bool borrar = false)
    {
        if (await BuscarRutina(id) is not { } rutina)
        {
            return NotFound();
        }
        var hoy = calendario.Hoy;
        datos.Fecha = datos.Fecha.Date;
        if (borrar)
        {
            datos.Ejercicios.Clear();
        }
        if (datos.Fecha > hoy || datos.Fecha < hoy.AddYears(-5))
        {
            ModelState.AddModelError(nameof(datos.Fecha), "Elige una fecha de hoy hacia atrás.");
        }
        for (var i = 0; i < datos.Ejercicios.Count; i++) // lo que no se hizo no se revisa
        {
            if (!datos.Ejercicios[i].Hecho)
            {
                foreach (var clave in ModelState.Keys.Where(k => k.StartsWith($"Ejercicios[{i}].")).ToList())
                {
                    ModelState.Remove(clave);
                }
            }
        }
        var anteriores = await DelDia(id, datos.Fecha).ToListAsync();
        var permitidos = rutina.Ejercicios.Select(e => e.EjercicioId).Concat(anteriores.Select(p => p.EjercicioId)).ToHashSet();
        var hechos = datos.Ejercicios.Where(e => e.Hecho).DistinctBy(e => e.EjercicioId).ToList();
        if (hechos.Any(e => !permitidos.Contains(e.EjercicioId)))
        {
            return NotFound();
        }
        if (hechos.Count == 0 && anteriores.Count == 0)
        {
            ModelState.AddModelError("", "Marca al menos un ejercicio.");
        }
        if (!ModelState.IsValid)
        {
            return View(await Sesion(rutina, datos.Fecha, datos));
        }

        // En una sola transacción: si algo falla, la sesión anterior queda como estaba
        await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            await DelDia(id, datos.Fecha).ExecuteDeleteAsync();
            db.AddRange(hechos.Select(e => new ProgresoEntrenamiento
            {
                ClienteId = acceso.MiId, RutinaId = id, EjercicioId = e.EjercicioId, Fecha = datos.Fecha,
                SeriesRealizadas = e.Series, Repeticiones = e.Repeticiones, PesoUsadoKg = e.Peso > 0 ? e.Peso : null, Notas = e.Notas,
            }));
            await db.SaveChangesAsync();
            await transaccion.CommitAsync();
        });
        TempData["Aviso"] = hechos.Count == 0 ? "Sesión borrada." : "Entrenamiento guardado.";
        return RedirectToAction(nameof(Index));
    }

    private IQueryable<ProgresoEntrenamiento> DelDia(int rutina, DateTime fecha)
    {
        var yo = acceso.MiId;
        return db.Progresos.Where(p => p.ClienteId == yo && p.RutinaId == rutina && p.Fecha >= fecha && p.Fecha < fecha.AddDays(1));
    }

    /// <summary>Una rutina con la que la persona entrena, o con la que ya entrenó y quiere corregir.</summary>
    private Task<Rutina?> BuscarRutina(int id)
    {
        var yo = acceso.MiId;
        return db.Rutinas.AsNoTracking().Include(r => r.Ejercicios.OrderBy(e => e.Orden)).ThenInclude(e => e.Ejercicio)
            .FirstOrDefaultAsync(r => r.Id == id && (r.Activa && r.Asignaciones.Any(a => a.ClienteId == yo) || r.Progresos.Any(p => p.ClienteId == yo)));
    }

    private async Task<PaginaSesion> Sesion(Rutina rutina, DateTime fecha, SesionFormulario? enviado)
    {
        var yo = acceso.MiId;
        var delDia = (await DelDia(rutina.Id, fecha).AsNoTracking().Include(p => p.Ejercicio).OrderBy(p => p.Id).ToListAsync()).DistinctBy(p => p.EjercicioId).ToDictionary(p => p.EjercicioId);
        // Un ejercicio que ya se registró pero salió de la rutina también se puede corregir
        rutina.Ejercicios.AddRange(delDia.Values.Where(p => rutina.Ejercicios.All(e => e.EjercicioId != p.EjercicioId))
            .Select(p => new RutinaEjercicio { EjercicioId = p.EjercicioId, Ejercicio = p.Ejercicio, Series = p.SeriesRealizadas, Repeticiones = p.Repeticiones }).ToList());
        var ids = rutina.Ejercicios.Select(e => e.EjercicioId).ToList();
        var ultimas = (await db.Progresos.AsNoTracking().Where(p => p.ClienteId == yo && ids.Contains(p.EjercicioId) && p.Fecha < fecha)
            .GroupBy(p => p.EjercicioId).Select(g => g.OrderByDescending(p => p.Fecha).ThenByDescending(p => p.Id).First()).ToListAsync()).ToDictionary(p => p.EjercicioId);

        var formulario = new SesionFormulario
        {
            Fecha = fecha,
            Ejercicios = rutina.Ejercicios.Select(plan =>
            {
                if (enviado?.Ejercicios.Find(e => e.EjercicioId == plan.EjercicioId) is { } escrito)
                {
                    return escrito;
                }
                var hecho = delDia.GetValueOrDefault(plan.EjercicioId);
                return new SesionFormulario.Registro
                {
                    EjercicioId = plan.EjercicioId, Hecho = hecho is not null,
                    Series = hecho?.SeriesRealizadas ?? plan.Series, Repeticiones = hecho?.Repeticiones ?? plan.Repeticiones,
                    Peso = hecho is null ? ultimas.GetValueOrDefault(plan.EjercicioId)?.PesoUsadoKg : hecho.PesoUsadoKg, Notas = hecho?.Notas,
                };
            }).ToList(),
        };
        return new PaginaSesion(rutina, formulario, ultimas, delDia.Count > 0);
    }
}
