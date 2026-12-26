using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace GymYanten.Servicios;

public static class Textos
{
    /// <summary>El nombre para mostrar de una opción: CuerpoCompleto → "Cuerpo completo".</summary>
    public static string Texto(this Enum valor) =>
        valor.GetType().GetField(valor.ToString())?.GetCustomAttribute<DisplayAttribute>()?.Name ?? valor.ToString();

    public static string Kilos(this decimal valor) => $"{valor:#,0.##} kg";

    public static string Dia(this DateTime fecha) => fecha.ToString("d MMM yyyy");
}
