using GymYanten.Models;
using GymYanten.Servicios;
using Microsoft.AspNetCore.Identity;

namespace GymYanten.Data;

/// <summary>Personas y entrenamientos inventados, para ver la aplicación con datos. Siempre genera lo mismo.</summary>
public static class Demostracion
{
    private record Cliente(string Nombre, string Apellido, string Rutina, int Semanas, int DiasFuera, double Ritmo, int Desde = 0);

    public static async Task Cargar(ApplicationDbContext db, UserManager<ApplicationUser> usuarios, string clave)
    {
        var laura = await Inicio.Crear(usuarios, "Laura", "Ortega", "laura@example.com", clave, Roles.Entrenador);
        var mateo = await Inicio.Crear(usuarios, "Mateo", "Rosero", "mateo@example.com", clave, Roles.Entrenador);

        var e = new[]
        {
            Ejercicio("Press de banca", GrupoMuscular.Pecho, true, "Baja la barra al pecho y empuja sin despegar la espalda."),
            Ejercicio("Remo con barra", GrupoMuscular.Espalda, true, "Espalda firme e inclinada; lleva la barra al abdomen."),
            Ejercicio("Press militar", GrupoMuscular.Hombros, true, "Empuja la barra por encima de la cabeza, sin arquearte."),
            Ejercicio("Curl con mancuernas", GrupoMuscular.Biceps, true, "Codos quietos, sube y baja con control."),
            Ejercicio("Fondos en banco", GrupoMuscular.Triceps, false, "Manos en el banco, baja hasta doblar los codos en ángulo recto."),
            Ejercicio("Sentadilla", GrupoMuscular.Piernas, true, "Baja la cadera con el pecho arriba y las rodillas hacia afuera."),
            Ejercicio("Zancadas", GrupoMuscular.Piernas, true, "Un paso largo al frente; la rodilla de atrás casi toca el suelo."),
            Ejercicio("Puente de glúteo", GrupoMuscular.Gluteos, false, "Sube la cadera y sostén un segundo arriba."),
            Ejercicio("Plancha", GrupoMuscular.Abdomen, false, "Cuerpo recto sobre los antebrazos. Cada repetición es un segundo."),
            Ejercicio("Peso muerto", GrupoMuscular.CuerpoCompleto, true, "Empuja el suelo con la barra pegada a las piernas."),
        }.ToDictionary(x => x.Nombre);

        var rutinas = new[]
        {
            Rutina("Fuerza total", "Los básicos con barra, tres días por semana.", NivelRutina.Intermedio, 60, laura, [("Sentadilla", 4, 6), ("Press de banca", 4, 6), ("Remo con barra", 4, 8), ("Plancha", 3, 45)]),
            Rutina("Primer mes", "Técnica y costumbre antes que peso.", NivelRutina.Principiante, 40, mateo, [("Sentadilla", 3, 10), ("Press de banca", 3, 10), ("Puente de glúteo", 3, 15), ("Plancha", 3, 30)]),
            Rutina("Torso y pierna", "Dos días de torso y dos de pierna.", NivelRutina.Intermedio, 75, laura, [("Press de banca", 4, 8), ("Remo con barra", 4, 8), ("Press militar", 3, 8), ("Sentadilla", 4, 8), ("Zancadas", 3, 10), ("Curl con mancuernas", 3, 12)]),
            Rutina("Potencia", "Series cortas con cargas altas y descanso largo.", NivelRutina.Avanzado, 70, mateo, [("Peso muerto", 5, 3), ("Sentadilla", 5, 3), ("Press militar", 5, 5)]),
        }.ToDictionary(x => x.Nombre);
        db.AddRange(e.Values);
        db.AddRange(rutinas.Values);

        var azar = new Random(7);
        var hoy = new Calendario(TimeProvider.System).Hoy;
        // Ritmo: cuánto sube el peso cada semana. DiasFuera: hace cuánto dejó de venir.
        foreach (var c in new Cliente[]
        {
            new("Diana", "Paz", "Fuerza total", 24, 0, .016), new("Julián", "Mora", "Torso y pierna", 20, 1, .002),
            new("Sara", "Benavides", "Torso y pierna", 16, 19, .012), new("Andrés", "Villota", "Potencia", 18, 0, .010),
            new("Camila", "Erazo", "Primer mes", 5, 2, .030), new("Tomás", "Guerrero", "Fuerza total", 22, 31, .008),
            new("Valeria", "Coral", "Fuerza total", 12, 3, .014),
        })
        {
            var correo = $"{c.Nombre.ToLowerInvariant().Replace('á', 'a').Replace('é', 'e')}@example.com";
            var persona = await Inicio.Crear(usuarios, c.Nombre, c.Apellido, correo, clave, Roles.Cliente);
            var rutina = rutinas[c.Rutina];
            db.Add(new Asignacion { Rutina = rutina, Cliente = persona, Fecha = hoy.AddDays(-7 * c.Semanas) });
            var nivel = .8 + azar.NextDouble() * .4;
            var inicio = hoy.AddDays(-7 * c.Semanas);
            for (var dia = inicio; dia <= hoy.AddDays(-c.DiasFuera); dia = dia.AddDays(1))
            {
                var toca = dia.DayOfWeek is DayOfWeek.Monday or DayOfWeek.Wednesday or DayOfWeek.Friday || (dia == hoy.AddDays(-c.DiasFuera));
                if (!toca || azar.NextDouble() < .14)
                {
                    continue;
                }
                var semana = (dia - inicio).Days / 7;
                foreach (var plan in rutina.Ejercicios)
                {
                    var peso = PesoInicial(plan.Ejercicio!.Nombre) * nivel * (1 + c.Ritmo * semana) * (.97 + azar.NextDouble() * .05);
                    db.Add(new ProgresoEntrenamiento
                    {
                        Cliente = persona, Rutina = rutina, Ejercicio = plan.Ejercicio, Fecha = dia,
                        SeriesRealizadas = plan.Series, Repeticiones = Math.Max(1, plan.Repeticiones - (azar.NextDouble() < .25 ? 1 : 0)),
                        PesoUsadoKg = peso > 0 ? (decimal)(Math.Round(peso / 2.5) * 2.5) : null,
                    });
                }
            }
        }
        await db.SaveChangesAsync();

        Rutina Rutina(string nombre, string texto, NivelRutina nivel, int minutos, ApplicationUser entrenador, (string Nombre, int Series, int Repeticiones)[] plan) => new()
        {
            Nombre = nombre, Descripcion = texto, Nivel = nivel, DuracionEstimadaMinutos = minutos, Entrenador = entrenador,
            Ejercicios = plan.Select((p, i) => new RutinaEjercicio { Ejercicio = e[p.Nombre], Orden = i, Series = p.Series, Repeticiones = p.Repeticiones, DescansoSegundos = p.Repeticiones <= 6 ? 150 : 90 }).ToList(),
        };
    }

    private static Ejercicio Ejercicio(string nombre, GrupoMuscular grupo, bool equipo, string texto) => new() { Nombre = nombre, GrupoMuscular = grupo, RequiereEquipo = equipo, Descripcion = texto };

    private static double PesoInicial(string ejercicio) => ejercicio switch
    {
        "Press de banca" => 42.5, "Remo con barra" => 40, "Press militar" => 27.5, "Curl con mancuernas" => 10,
        "Sentadilla" => 55, "Zancadas" => 20, "Peso muerto" => 80, _ => 0,
    };
}
