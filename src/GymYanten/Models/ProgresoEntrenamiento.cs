using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GymYanten.Models;

/// <summary>Lo que un cliente hizo en un ejercicio, en una fecha.</summary>
public class ProgresoEntrenamiento
{
    public int Id { get; set; }

    [Required]
    public string ClienteId { get; set; } = string.Empty;

    [ForeignKey(nameof(ClienteId))]
    public ApplicationUser? Cliente { get; set; }

    public int RutinaId { get; set; }
    public Rutina? Rutina { get; set; }
    public int EjercicioId { get; set; }
    public Ejercicio? Ejercicio { get; set; }

    public DateTime Fecha { get; set; }
    public int SeriesRealizadas { get; set; }
    public int Repeticiones { get; set; }

    [Column(TypeName = "decimal(6,2)")]
    public decimal? PesoUsadoKg { get; set; }

    [StringLength(500)]
    public string? Notas { get; set; }

    public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;
}
