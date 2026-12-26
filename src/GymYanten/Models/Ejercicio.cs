using System.ComponentModel.DataAnnotations;

namespace GymYanten.Models;

public class Ejercicio
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Descripcion { get; set; }

    public GrupoMuscular GrupoMuscular { get; set; }
    public bool RequiereEquipo { get; set; }
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    public bool Activo { get; set; } = true;

    public ICollection<ProgresoEntrenamiento> Progresos { get; set; } = [];
}

public enum GrupoMuscular
{
    Pecho,
    Espalda,
    Hombros,
    [Display(Name = "Bíceps")] Biceps,
    [Display(Name = "Tríceps")] Triceps,
    Piernas,
    [Display(Name = "Glúteos")] Gluteos,
    Abdomen,
    Cardio,
    [Display(Name = "Cuerpo completo")] CuerpoCompleto
}
