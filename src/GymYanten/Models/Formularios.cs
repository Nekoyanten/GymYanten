using System.ComponentModel.DataAnnotations;

namespace GymYanten.Models;

// Lo que se recibe de cada formulario. Las entidades nunca se llenan directo desde el navegador:
// así nadie puede enviar un campo que no le corresponde, como el rol o el dueño de una rutina.

public class LoginFormulario
{
    [Required(ErrorMessage = "Escribe tu correo."), EmailAddress(ErrorMessage = "Escribe un correo válido."), Display(Name = "Correo")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Escribe tu contraseña."), DataType(DataType.Password), Display(Name = "Contraseña")]
    public string Password { get; set; } = "";

    public bool Recordarme { get; set; }
    public string? ReturnUrl { get; set; }
}

public class PersonaFormulario
{
    [Required(ErrorMessage = "Escribe el nombre."), StringLength(100, ErrorMessage = "Máximo {1} letras.")]
    public string Nombre { get; set; } = "";

    [Required(ErrorMessage = "Escribe el apellido."), StringLength(100, ErrorMessage = "Máximo {1} letras.")]
    public string Apellido { get; set; } = "";

    [RegularExpression(@"^\+?[0-9][0-9 ]{6,18}$", ErrorMessage = "Usa entre 7 y 19 números."), Display(Name = "Teléfono (opcional)")]
    public string? Telefono { get; set; }
}

public class CuentaNuevaFormulario : PersonaFormulario
{
    [Required(ErrorMessage = "Escribe el correo."), EmailAddress(ErrorMessage = "Escribe un correo válido."), StringLength(200), Display(Name = "Correo")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Escribe una contraseña."), StringLength(100, MinimumLength = 10, ErrorMessage = "Usa entre {2} y {1} letras."), DataType(DataType.Password), Display(Name = "Contraseña")]
    public string Password { get; set; } = "";

    /// <summary>Solo lo usa la administración. En el registro público se ignora.</summary>
    public string Rol { get; set; } = Roles.Cliente;
}

public class UsuarioFormulario : PersonaFormulario
{
    public string Rol { get; set; } = Roles.Cliente;
    public bool Activo { get; set; }
}

public class ClaveFormulario
{
    [Required(ErrorMessage = "Escribe tu contraseña actual."), DataType(DataType.Password), Display(Name = "Contraseña actual")]
    public string Actual { get; set; } = "";

    [Required(ErrorMessage = "Escribe la nueva."), StringLength(100, MinimumLength = 10, ErrorMessage = "Usa entre {2} y {1} letras."), DataType(DataType.Password), Display(Name = "Contraseña nueva")]
    public string Nueva { get; set; } = "";
}

public class EjercicioFormulario
{
    [Required(ErrorMessage = "Escribe el nombre."), StringLength(150, ErrorMessage = "Máximo {1} letras.")]
    public string Nombre { get; set; } = "";

    [StringLength(1000, ErrorMessage = "Máximo {1} letras."), Display(Name = "Cómo se hace")]
    public string? Descripcion { get; set; }

    [Required(ErrorMessage = "Elige un grupo."), EnumDataType(typeof(GrupoMuscular), ErrorMessage = "Elige un grupo."), Display(Name = "Grupo muscular")]
    public GrupoMuscular? GrupoMuscular { get; set; }

    public bool RequiereEquipo { get; set; }
}

public class RutinaFormulario
{
    [Required(ErrorMessage = "Escribe el nombre."), StringLength(150, ErrorMessage = "Máximo {1} letras.")]
    public string Nombre { get; set; } = "";

    [StringLength(1000, ErrorMessage = "Máximo {1} letras."), Display(Name = "Descripción")]
    public string? Descripcion { get; set; }

    [EnumDataType(typeof(NivelRutina), ErrorMessage = "Elige un nivel.")]
    public NivelRutina Nivel { get; set; }

    [Range(5, 300, ErrorMessage = "Entre {1} y {2} minutos."), Display(Name = "Duración en minutos")]
    public int DuracionEstimadaMinutos { get; set; } = 60;

    [MaxLength(20)]
    public List<Renglon> Ejercicios { get; set; } = [];

    /// <summary>Un renglón sin ejercicio elegido se ignora.</summary>
    public class Renglon
    {
        public int? EjercicioId { get; set; }
        [Range(1, 20, ErrorMessage = "Series: de 1 a 20.")] public int Series { get; set; } = 3;
        [Range(1, 200, ErrorMessage = "Repeticiones: de 1 a 200.")] public int Repeticiones { get; set; } = 10;
        [Range(0, 600, ErrorMessage = "Descanso: de 0 a 600 segundos.")] public int DescansoSegundos { get; set; } = 90;
    }
}

public class SesionFormulario
{
    [Required(ErrorMessage = "Elige la fecha."), DataType(DataType.Date)]
    public DateTime Fecha { get; set; }

    [MaxLength(40)]
    public List<Registro> Ejercicios { get; set; } = [];

    public class Registro
    {
        public int EjercicioId { get; set; }
        public bool Hecho { get; set; }
        [Range(1, 20, ErrorMessage = "Series: de 1 a 20.")] public int Series { get; set; }
        [Range(1, 500, ErrorMessage = "Repeticiones: de 1 a 500.")] public int Repeticiones { get; set; }
        [Range(0, 500, ErrorMessage = "Peso: de 0 a 500 kg.")] public decimal? Peso { get; set; }
        [StringLength(500, ErrorMessage = "Nota: máximo {1} letras.")] public string? Notas { get; set; }
    }
}
