namespace GymYanten.Models;

public static class Roles
{
    public const string Administrador = "Administrador";
    public const string Entrenador = "Entrenador";
    public const string Cliente = "Cliente";

    /// <summary>Quienes arman rutinas y acompañan clientes.</summary>
    public const string Equipo = $"{Administrador},{Entrenador}";

    public static readonly string[] Todos = [Administrador, Entrenador, Cliente];
}
