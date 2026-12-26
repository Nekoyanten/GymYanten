using GymYanten.Servicios;

namespace GymYanten.Models;

// Lo que cada página necesita para dibujarse.

public record PuntoGrafica(string Eje, string Detalle, double Valor, DateTime Fecha);

public record Grafica(string Titulo, IReadOnlyList<PuntoGrafica> Puntos, string Unidad, bool Linea = false, string Vacia = "Aún no hay datos.");

public record PaginaProgreso(ApplicationUser Cliente, bool EsPropio, int Semanas, Resumen Resumen, IReadOnlyList<Marca> Marcas, int? EjercicioId, Grafica Volumen, Grafica? Avance, bool AvanceEnPeso);

public record PaginaHistorial(ApplicationUser Cliente, bool EsPropio, IReadOnlyList<Sesion> Sesiones, int Pagina, bool HayMas);

public record Sesion(DateTime Fecha, int RutinaId, string Rutina, IReadOnlyList<ProgresoEntrenamiento> Ejercicios);

public record PaginaSesion(Rutina Rutina, SesionFormulario Formulario, IReadOnlyDictionary<int, ProgresoEntrenamiento> Ultimas, bool YaRegistrada);

public record PaginaRutina(Rutina Rutina, bool PuedeEditar, IReadOnlyList<ApplicationUser> SinAsignar);

public record PaginaFormularioRutina(int? Id, RutinaFormulario Formulario, IReadOnlyList<Ejercicio> Catalogo);

public record PaginaUsuarios(string? Buscar, bool Inactivos, IReadOnlyList<UsuarioFila> Usuarios);

public record UsuarioFila(string Id, string Nombre, string Email, string? Telefono, string Rol, DateTime Desde, bool Activo);

public record ClienteFila(string Id, string Nombre, int SesionesUltimoMes, DateTime? Ultima, int? DiasSinEntrenar);

public record PaginaEquipo(IReadOnlyList<ClienteFila> Clientes, int ActivosEstaSemana, int SesionesEstaSemana, Grafica Sesiones)
{
    public const int DiasDeAlerta = 14;
    public IEnumerable<ClienteFila> Ausentes => Clientes.Where(c => c.DiasSinEntrenar is null or >= DiasDeAlerta).OrderByDescending(c => c.DiasSinEntrenar ?? int.MaxValue);
}
