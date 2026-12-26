using GymYanten.Models;
using GymYanten.Servicios;

namespace GymYanten.Pruebas;

/// <summary>Los cálculos, con números que se pueden revisar a mano.</summary>
public class EstadisticasPruebas
{
    private static readonly DateTime Hoy = new(2026, 3, 18); // miércoles; la semana empezó el lunes 16

    private static ProgresoEntrenamiento Registro(DateTime fecha, decimal? peso = 50, int repeticiones = 10, int series = 3) =>
        new() { Fecha = fecha, PesoUsadoKg = peso, Repeticiones = repeticiones, SeriesRealizadas = series, EjercicioId = 1, Ejercicio = new Ejercicio { Id = 1, Nombre = "Sentadilla", GrupoMuscular = GrupoMuscular.Piernas } };

    [Theory]
    [InlineData(60, 8, 76)]   // 60 × (1 + 8/30)
    [InlineData(100, 1, 100)] // una sola repetición ya es el máximo
    public void La_fuerza_estimada_usa_Epley(int peso, int repeticiones, int esperado) => Assert.Equal(esperado, Estadisticas.FuerzaEstimada(peso, repeticiones));

    [Theory]
    [InlineData(50, 13)]
    [InlineData(0, 5)]
    [InlineData(null, 5)]
    public void Sin_datos_confiables_no_hay_estimacion(int? peso, int repeticiones) => Assert.Null(Estadisticas.FuerzaEstimada(peso, repeticiones));

    [Fact]
    public void El_volumen_multiplica_y_sin_peso_es_cero()
    {
        Assert.Equal(1500, Estadisticas.Volumen(Registro(Hoy)));
        Assert.Equal(0, Estadisticas.Volumen(Registro(Hoy, peso: null)));
    }

    [Theory]
    [InlineData("2026-03-16", "2026-03-16")]
    [InlineData("2026-03-22", "2026-03-16")] // el domingo cierra la semana
    [InlineData("2026-03-23", "2026-03-23")]
    public void La_semana_empieza_el_lunes(string dia, string lunes) => Assert.Equal(DateTime.Parse(lunes), Estadisticas.Lunes(DateTime.Parse(dia)));

    [Fact]
    public void La_racha_cuenta_semanas_seguidas()
    {
        DateTime[] tres = [Hoy, Hoy.AddDays(-7), Hoy.AddDays(-14), Hoy.AddDays(-28)];
        Assert.Equal(3, Estadisticas.Racha(tres, Hoy));
        Assert.Equal(2, Estadisticas.Racha(tres[1..], Hoy)); // esta semana aún puede entrenar
        Assert.Equal(0, Estadisticas.Racha([Hoy.AddDays(-14)], Hoy));
        Assert.Equal(0, Estadisticas.Racha([], Hoy));
    }

    [Fact]
    public void El_resumen_incluye_semanas_vacias_y_compara_con_el_periodo_anterior()
    {
        var resumen = Estadisticas.Resumir([Registro(Hoy), Registro(Hoy, series: 1), Registro(Hoy.AddDays(-14)), Registro(Hoy.AddDays(-28), series: 2)], Hoy, 4);

        Assert.Equal(2, resumen.Sesiones); // dos registros el mismo día son una sesión
        Assert.Equal(3500, resumen.Volumen);
        Assert.Equal([0, 1500, 0, 2000], resumen.Semanas.Select(s => (int)s.Volumen));
        Assert.Equal(250, resumen.CambioVolumen); // de 1000 a 3500
        Assert.Equal((GrupoMuscular.Piernas, 7), resumen.Grupos.Single());
    }

    [Fact]
    public void La_comparacion_corta_el_periodo_anterior_en_el_mismo_dia()
    {
        // El jueves de hace cuatro semanas no tiene equivalente todavía: hoy es miércoles
        var resumen = Estadisticas.Resumir([Registro(Hoy), Registro(Hoy.AddDays(-28)), Registro(Hoy.AddDays(-27))], Hoy, 4);

        Assert.Equal(0, resumen.CambioVolumen);
    }

    [Theory]
    [InlineData(50, 55, Tendencia.Sube)]
    [InlineData(55, 50, Tendencia.Baja)]
    [InlineData(50, 50, Tendencia.Igual)]
    [InlineData(null, 50, Tendencia.Nuevo)]
    [InlineData(50, null, Tendencia.Pausado)]
    public void La_tendencia_compara_lo_reciente_con_lo_anterior(int? antes, int? ahora, Tendencia esperada)
    {
        List<ProgresoEntrenamiento> registros = [];
        if (antes is not null) registros.Add(Registro(Hoy.AddDays(-40), antes));
        if (ahora is not null) registros.Add(Registro(Hoy.AddDays(-2), ahora));

        var marca = Assert.Single(Estadisticas.Marcas(registros, Hoy));
        Assert.Equal(esperada, marca.Tendencia);
        Assert.Equal(Math.Max(antes ?? 0, ahora ?? 0), marca.MejorPeso);
    }
}
