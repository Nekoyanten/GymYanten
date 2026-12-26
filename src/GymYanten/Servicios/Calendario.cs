namespace GymYanten.Servicios;

/// <summary>El día en Colombia, sin importar la zona horaria del servidor.</summary>
public class Calendario(TimeProvider reloj)
{
    private static readonly TimeZoneInfo Zona = TimeZoneInfo.FindSystemTimeZoneById("America/Bogota");

    public DateTime Hoy => TimeZoneInfo.ConvertTime(reloj.GetUtcNow(), Zona).Date;
}
