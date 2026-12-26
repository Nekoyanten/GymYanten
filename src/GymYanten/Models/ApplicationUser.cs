using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace GymYanten.Models;

public class ApplicationUser : IdentityUser
{
    [Required, StringLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Apellido { get; set; } = string.Empty;

    public DateTime? FechaNacimiento { get; set; }

    [StringLength(20)]
    public string? Telefono { get; set; }

    [StringLength(250)]
    public string? Direccion { get; set; }

    public string? FotoPerfil { get; set; }
    public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;
    public bool Activo { get; set; } = true;

    [NotMapped]
    public string NombreCompleto => $"{Nombre} {Apellido}";

    public ICollection<ProgresoEntrenamiento> Progresos { get; set; } = [];
}
