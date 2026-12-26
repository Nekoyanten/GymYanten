using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GymYanten.Models;

public class Rutina
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Descripcion { get; set; }

    public NivelRutina Nivel { get; set; }
    public int DuracionEstimadaMinutos { get; set; }
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    public bool Activa { get; set; } = true;

    [Required]
    public string EntrenadorId { get; set; } = string.Empty;

    [ForeignKey(nameof(EntrenadorId))]
    public ApplicationUser? Entrenador { get; set; }

    public List<RutinaEjercicio> Ejercicios { get; set; } = [];
    public List<Asignacion> Asignaciones { get; set; } = [];
    public ICollection<ProgresoEntrenamiento> Progresos { get; set; } = [];
}

public enum NivelRutina { Principiante, Intermedio, Avanzado }

/// <summary>Un ejercicio dentro de una rutina, con lo que se espera hacer.</summary>
public class RutinaEjercicio
{
    public int Id { get; set; }
    public int RutinaId { get; set; }
    public Rutina? Rutina { get; set; }
    public int EjercicioId { get; set; }
    public Ejercicio? Ejercicio { get; set; }
    public int Orden { get; set; }
    public int Series { get; set; }
    public int Repeticiones { get; set; }
    public int DescansoSegundos { get; set; }
}

/// <summary>Quién entrena con cada rutina.</summary>
public class Asignacion
{
    public int RutinaId { get; set; }
    public Rutina? Rutina { get; set; }
    public string ClienteId { get; set; } = string.Empty;
    public ApplicationUser? Cliente { get; set; }
    public DateTime Fecha { get; set; } = DateTime.UtcNow;
}
