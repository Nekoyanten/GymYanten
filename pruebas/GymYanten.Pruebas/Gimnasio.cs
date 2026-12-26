using System.Net;
using System.Text.RegularExpressions;
using GymYanten.Data;
using GymYanten.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace GymYanten.Pruebas;

/// <summary>
/// La aplicación completa contra una base de SQL Server nueva, que se borra al terminar.
/// Usa LocalDB, o el servidor que indique la variable PRUEBAS_SQL.
/// </summary>
public class Gimnasio : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Clave = "una frase de prueba";
    private readonly string conexion = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("PRUEBAS_SQL") ?? @"Server=(localdb)\MSSQLLocalDB;Trusted_Connection=True") { InitialCatalog = $"GymPruebas_{Guid.NewGuid():N}" }.ConnectionString;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureLogging(registro => registro.ClearProviders());
        builder.UseEnvironment("Production"); // con las mismas páginas de error que verá la gente
        builder.UseSetting("ConnectionStrings:DefaultConnection", conexion);
        builder.UseSetting("Admin:Correo", "admin@example.com");
        builder.UseSetting("Admin:Clave", Clave);
        builder.UseSetting("Demo:Clave", Clave);
        builder.UseSetting("IntentosPorMinuto", "10000");
    }

    public Task InitializeAsync() => Datos(db => db.Users.CountAsync());

    async Task IAsyncLifetime.DisposeAsync()
    {
        await Datos(db => db.Database.EnsureDeletedAsync());
        await base.DisposeAsync();
    }

    public async Task<T> Datos<T>(Func<ApplicationDbContext, Task<T>> consulta)
    {
        using var alcance = Services.CreateScope();
        return await consulta(alcance.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }

    public Task<string> Id(string correo) => Datos(db => db.Users.Where(u => u.Email == correo).Select(u => u.Id).SingleAsync());
    public Task<int> Rutina(string nombre) => Datos(db => db.Rutinas.Where(r => r.Nombre == nombre).Select(r => r.Id).SingleAsync());

    public Navegador Anonimo() => new(CreateClient(new() { AllowAutoRedirect = false, BaseAddress = new("https://localhost") }));

    public async Task<Navegador> Entrar(string correo, string clave = Clave)
    {
        var navegador = Anonimo();
        var respuesta = await navegador.Enviar("/Account/Login", "/Account/Login", ("Email", correo), ("Password", clave));
        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        return navegador;
    }

    /// <summary>Una persona nueva, para las pruebas que cambian datos.</summary>
    public async Task<(Navegador Navegador, string Id, string Correo)> Nueva(string rol = Roles.Cliente)
    {
        var correo = $"{Guid.NewGuid():N}@example.com";
        using var alcance = Services.CreateScope();
        var persona = await Inicio.Crear(alcance.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(), "Persona", "Nueva", correo, Clave, rol);
        return (await Entrar(correo), persona.Id, correo);
    }

    public async Task Asignar(int rutina, string cliente) => await Datos(async db =>
    {
        db.Add(new Asignacion { RutinaId = rutina, ClienteId = cliente });
        return await db.SaveChangesAsync();
    });
}

/// <summary>Se comporta como un navegador: guarda cookies y envía el código de seguridad del formulario.</summary>
public partial class Navegador(HttpClient cliente)
{
    public Task<HttpResponseMessage> Abrir(string ruta) => cliente.GetAsync(ruta);

    public async Task<string> Leer(string ruta)
    {
        var respuesta = await cliente.GetAsync(ruta);
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        return WebUtility.HtmlDecode(await respuesta.Content.ReadAsStringAsync());
    }

    public async Task<HttpResponseMessage> Enviar(string pagina, string destino, params (string, string)[] campos)
    {
        var codigo = Codigo().Match(await (await cliente.GetAsync(pagina)).Content.ReadAsStringAsync()).Groups[1].Value;
        return await cliente.PostAsync(destino, new FormUrlEncodedContent(campos.Append(("__RequestVerificationToken", codigo)).Select(c => new KeyValuePair<string, string>(c.Item1, c.Item2))));
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex Codigo();
}
