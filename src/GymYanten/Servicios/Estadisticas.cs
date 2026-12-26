using GymYanten.Models;

namespace GymYanten.Servicios;

public record Semana(DateTime Lunes, int Sesiones, decimal Volumen);

public record Resumen(int Sesiones, decimal Volumen, decimal? CambioVolumen, int Racha, IReadOnlyList<Semana> Semanas, IReadOnlyList<(GrupoMuscular Grupo, int Series)> Grupos);

public enum Tendencia { Nuevo, Sube, Igual, Baja, Pausado }

/// <summary>La mejor marca de un ejercicio y cómo va en las últimas cuatro semanas.</summary>
public record Marca(int EjercicioId, string Ejercicio, decimal MejorPeso, DateTime Fecha, decimal FuerzaEstimada, Tendencia Tendencia, decimal Cambio);

/// <summary>Los cálculos del progreso. No usan la base de datos, para poder probarlos con números conocidos.</summary>
public static class Estadisticas
{
    private const int DiasRecientes = 28;

    /// <summary>Kilos movidos: series × repeticiones × peso. Sin peso no suma.</summary>
    public static decimal Volumen(ProgresoEntrenamiento p) => p.SeriesRealizadas * p.Repeticiones * (p.PesoUsadoKg ?? 0);

    /// <summary>
    /// Peso máximo estimado para una repetición, con la fórmula de Epley.
    /// Permite comparar 60 kg × 8 con 65 kg × 5. Pasadas 12 repeticiones deja de ser confiable.
    /// </summary>
    public static decimal? FuerzaEstimada(decimal? peso, int repeticiones) => peso switch
    {
        null or <= 0 => null,
        _ when repeticiones is < 1 or > 12 => null,
        _ when repeticiones == 1 => peso,
        _ => Math.Round(peso.Value * (1 + repeticiones / 30m), 1),
    };

    public static DateTime Lunes(DateTime fecha) => fecha.Date.AddDays(-(((int)fecha.DayOfWeek + 6) % 7));

    public static Resumen Resumir(IReadOnlyCollection<ProgresoEntrenamiento> registros, DateTime hoy, int semanas)
    {
        var desde = Lunes(hoy).AddDays(-7 * (semanas - 1));
        var periodo = registros.Where(p => p.Fecha >= desde && p.Fecha < hoy.Date.AddDays(1)).ToList();
        // El período anterior se corta en el mismo día, para no comparar una semana a medias con una completa
        var anterior = registros.Where(p => p.Fecha >= desde.AddDays(-7 * semanas) && p.Fecha < hoy.Date.AddDays(1 - 7 * semanas)).Sum(Volumen);
        var volumen = periodo.Sum(Volumen);
        var porSemana = periodo.ToLookup(p => Lunes(p.Fecha));

        return new Resumen(
            periodo.Select(p => p.Fecha.Date).Distinct().Count(),
            volumen,
            anterior > 0 ? Math.Round((volumen / anterior - 1) * 100) : null,
            Racha(registros.Select(p => p.Fecha), hoy),
            // Las semanas sin entrenar también aparecen, en cero
            Enumerable.Range(0, semanas).Select(i => desde.AddDays(7 * i))
                .Select(lunes => new Semana(lunes, porSemana[lunes].Select(p => p.Fecha.Date).Distinct().Count(), porSemana[lunes].Sum(Volumen))).ToList(),
            periodo.GroupBy(p => p.Ejercicio!.GrupoMuscular).Select(g => (g.Key, g.Sum(p => p.SeriesRealizadas))).OrderByDescending(g => g.Item2).ToList());
    }

    /// <summary>Semanas seguidas con al menos un entrenamiento. La actual no la rompe si todavía está vacía.</summary>
    public static int Racha(IEnumerable<DateTime> fechas, DateTime hoy)
    {
        var semanas = fechas.Select(Lunes).ToHashSet();
        var lunes = Lunes(hoy);
        if (!semanas.Contains(lunes))
        {
            lunes = lunes.AddDays(-7);
        }
        var racha = 0;
        for (; semanas.Contains(lunes); lunes = lunes.AddDays(-7))
        {
            racha++;
        }
        return racha;
    }

    public static IReadOnlyList<Marca> Marcas(IEnumerable<ProgresoEntrenamiento> registros, DateTime hoy)
    {
        var corte = hoy.Date.AddDays(-DiasRecientes);
        return registros.Where(p => p.PesoUsadoKg > 0).GroupBy(p => (p.EjercicioId, p.Ejercicio!.Nombre)).Select(g =>
        {
            var mejor = g.OrderByDescending(p => p.PesoUsadoKg).ThenBy(p => p.Fecha).First();
            decimal? Maxima(bool reciente) => g.Where(p => p.Fecha > corte == reciente).Max(p => FuerzaEstimada(p.PesoUsadoKg, p.Repeticiones));
            var (antes, ahora) = (Maxima(false), Maxima(true));
            var cambio = antes > 0 && ahora > 0 ? Math.Round((ahora.Value / antes.Value - 1) * 100, 1) : 0;
            var tendencia = (antes, ahora, cambio) switch
            {
                (_, null, _) => Tendencia.Pausado,
                (null, _, _) => Tendencia.Nuevo,
                (_, _, >= 1) => Tendencia.Sube,
                (_, _, <= -1) => Tendencia.Baja,
                _ => Tendencia.Igual,
            };
            return new Marca(g.Key.EjercicioId, g.Key.Nombre, mejor.PesoUsadoKg!.Value, mejor.Fecha, Math.Max(antes ?? 0, ahora ?? 0), tendencia, cambio);
        }).OrderBy(m => m.Ejercicio).ToList();
    }
}
