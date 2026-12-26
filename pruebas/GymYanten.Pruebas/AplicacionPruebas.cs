using System.Net;
using GymYanten.Models;
using GymYanten.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GymYanten.Pruebas;

public class AplicacionPruebas(Gimnasio gimnasio) : IClassFixture<Gimnasio>
{
    private static readonly string Hoy = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("America/Bogota")).ToString("yyyy-MM-dd");

    // ── Cuentas ──

    [Fact]
    public async Task Una_cuenta_desactivada_no_entra_y_si_estaba_adentro_sale()
    {
        var (persona, id, correo) = await gimnasio.Nueva();
        await persona.Leer("/Rutinas");
        var admin = await gimnasio.Entrar("admin@example.com");
        await admin.Enviar($"/Admin/Editar/{id}", $"/Admin/Editar/{id}", ("Nombre", "Persona"), ("Apellido", "Nueva"), ("Rol", Roles.Cliente), ("Activo", "false"));

        Assert.StartsWith("/Account/Login", (await persona.Abrir("/Rutinas")).Headers.Location!.PathAndQuery);
        Assert.Equal(HttpStatusCode.OK, (await gimnasio.Anonimo().Enviar("/Account/Login", "/Account/Login", ("Email", correo), ("Password", Gimnasio.Clave))).StatusCode);
    }

    [Fact]
    public async Task Cambiar_el_rol_se_aplica_de_inmediato()
    {
        var (persona, id, _) = await gimnasio.Nueva(Roles.Entrenador);
        await persona.Leer("/Equipo");
        var admin = await gimnasio.Entrar("admin@example.com");
        await admin.Enviar($"/Admin/Editar/{id}", $"/Admin/Editar/{id}", ("Nombre", "Persona"), ("Apellido", "Nueva"), ("Rol", Roles.Cliente), ("Activo", "true"));

        Assert.Equal(HttpStatusCode.Redirect, (await persona.Abrir("/Equipo")).StatusCode);
    }

    [Fact]
    public async Task El_registro_siempre_crea_clientes()
    {
        var correo = $"{Guid.NewGuid():N}@example.com";
        var visita = gimnasio.Anonimo();
        await visita.Enviar("/Account/Registro", "/Account/Registro", ("Nombre", "Ana"), ("Apellido", "Prueba"), ("Email", correo), ("Password", Gimnasio.Clave), ("Rol", Roles.Administrador));

        await visita.Leer("/Rutinas");
        Assert.Equal("/Home/Aviso/403", (await visita.Abrir("/Admin")).Headers.Location!.AbsolutePath);
    }

    [Fact]
    public async Task Cinco_intentos_fallidos_bloquean_la_cuenta()
    {
        var (_, _, correo) = await gimnasio.Nueva();
        for (var i = 0; i < 5; i++)
        {
            await gimnasio.Anonimo().Enviar("/Account/Login", "/Account/Login", ("Email", correo), ("Password", "otra cosa"));
        }
        Assert.Equal(HttpStatusCode.OK, (await gimnasio.Anonimo().Enviar("/Account/Login", "/Account/Login", ("Email", correo), ("Password", Gimnasio.Clave))).StatusCode);
    }

    [Fact]
    public async Task Al_entrar_no_se_puede_enviar_a_otro_sitio()
    {
        var respuesta = await gimnasio.Anonimo().Enviar("/Account/Login", "/Account/Login", ("Email", "diana@example.com"), ("Password", Gimnasio.Clave), ("ReturnUrl", "https://otro.example"));
        Assert.Equal("/", respuesta.Headers.Location!.OriginalString);
    }

    [Fact]
    public void Las_contrasenas_de_la_primera_version_sirven_y_se_renuevan()
    {
        // Generada con el código anterior para "Entrenar2025"
        var anterior = Convert.ToBase64String([0x02, .. Enumerable.Repeat((byte)7, 16), .. System.Security.Cryptography.Rfc2898DeriveBytes.Pbkdf2("Entrenar2025", Enumerable.Repeat((byte)7, 16).ToArray(), 100_000, System.Security.Cryptography.HashAlgorithmName.SHA256, 32)]);
        var claves = new Claves(Options.Create(new PasswordHasherOptions()));
        var persona = new ApplicationUser();

        Assert.Equal(PasswordVerificationResult.SuccessRehashNeeded, claves.VerifyHashedPassword(persona, anterior, "Entrenar2025"));
        Assert.Equal(PasswordVerificationResult.Failed, claves.VerifyHashedPassword(persona, anterior, "entrenar2025"));
        Assert.Equal(PasswordVerificationResult.Success, claves.VerifyHashedPassword(persona, claves.HashPassword(persona, "nueva"), "nueva"));
    }

    // ── Quién ve qué ──

    [Theory]
    [InlineData("/Equipo")]
    [InlineData("/Admin")]
    [InlineData("/Rutinas/Crear")]
    [InlineData("/Ejercicios/Crear")]
    public async Task Un_cliente_no_entra_a_las_paginas_del_equipo(string ruta)
    {
        var diana = await gimnasio.Entrar("diana@example.com");
        Assert.Equal("/Home/Aviso/403", (await diana.Abrir(ruta)).Headers.Location!.AbsolutePath);
    }

    [Theory]
    [InlineData("/Progreso")]
    [InlineData("/Progreso/Historial")]
    [InlineData("/Progreso/Exportar")]
    public async Task Cada_quien_ve_su_progreso_y_el_de_quienes_acompana(string pagina)
    {
        var (index, id) = (pagina == "/Progreso" ? "/Progreso/Index" : pagina, await gimnasio.Id("diana@example.com"));

        Assert.Equal(HttpStatusCode.Redirect, (await gimnasio.Anonimo().Abrir($"{index}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await (await gimnasio.Entrar("sara@example.com")).Abrir($"{index}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await (await gimnasio.Entrar("mateo@example.com")).Abrir($"{index}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await (await gimnasio.Entrar("laura@example.com")).Abrir($"{index}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await (await gimnasio.Entrar("admin@example.com")).Abrir($"{index}/{id}")).StatusCode);
    }

    [Fact]
    public async Task Nadie_abre_ni_cambia_una_rutina_ajena()
    {
        var id = await gimnasio.Rutina("Potencia"); // es de Mateo
        var laura = await gimnasio.Entrar("laura@example.com");

        Assert.Equal(HttpStatusCode.NotFound, (await laura.Abrir($"/Rutinas/Detalles/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await laura.Abrir($"/Rutinas/Editar/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await laura.Enviar("/Rutinas/Crear", $"/Rutinas/Archivar/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await (await gimnasio.Entrar("diana@example.com")).Abrir($"/Progreso/Entrenar/{id}")).StatusCode);
        Assert.True(await gimnasio.Datos(db => db.Rutinas.Where(r => r.Id == id).Select(r => r.Activa).SingleAsync()));
    }

    [Fact]
    public async Task Un_cliente_no_ve_quien_mas_usa_su_rutina()
    {
        var pagina = await (await gimnasio.Entrar("diana@example.com")).Leer($"/Rutinas/Detalles/{await gimnasio.Rutina("Fuerza total")}");
        Assert.Contains("Sentadilla", pagina);
        Assert.DoesNotContain("Valeria", pagina);
    }

    [Fact]
    public async Task Sin_el_codigo_del_formulario_no_se_guarda()
    {
        var admin = await gimnasio.Entrar("admin@example.com");
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.Enviar("/Home/Ayuda?sin-formulario", "/Ejercicios/Crear", ("Nombre", "x"), ("__RequestVerificationToken", "falso"))).StatusCode);
    }

    [Fact]
    public async Task La_administracion_no_puede_quitarse_el_acceso_a_si_misma()
    {
        var admin = await gimnasio.Entrar("admin@example.com");
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Abrir($"/Admin/Editar/{await gimnasio.Id("admin@example.com")}")).StatusCode);
    }

    // ── Entrenar ──

    [Fact]
    public async Task Una_sesion_se_guarda_se_corrige_y_se_borra()
    {
        var (persona, id, _) = await gimnasio.Nueva();
        var rutina = await gimnasio.Rutina("Fuerza total");
        await gimnasio.Asignar(rutina, id);
        var ejercicio = await gimnasio.Datos(db => db.Ejercicios.Where(e => e.Nombre == "Sentadilla").Select(e => e.Id).SingleAsync());
        var ruta = $"/Progreso/Entrenar/{rutina}";
        (string, string)[] Sesion(string peso) => [("Fecha", Hoy), ("Ejercicios[0].EjercicioId", $"{ejercicio}"), ("Ejercicios[0].Hecho", "true"), ("Ejercicios[0].Series", "4"), ("Ejercicios[0].Repeticiones", "6"), ("Ejercicios[0].Peso", peso), ("__Invariant", "Ejercicios[0].Peso")];
        Task<List<decimal?>> Pesos() => gimnasio.Datos(db => db.Progresos.Where(p => p.ClienteId == id).Select(p => p.PesoUsadoKg).ToListAsync());

        await persona.Enviar(ruta, ruta, Sesion("42.5"));
        Assert.Equal([42.5m], await Pesos()); // y no 425: el punto del navegador no es separador de miles
        await persona.Enviar(ruta, ruta, Sesion("45"));
        Assert.Equal([45m], await Pesos());
        await persona.Enviar(ruta, ruta, Sesion("9000"));
        Assert.Equal([45m], await Pesos());
        await persona.Enviar(ruta, ruta, ("Fecha", Hoy), ("borrar", "true"));
        Assert.Empty(await Pesos());
    }

    [Fact]
    public async Task No_se_registran_fechas_futuras_ni_ejercicios_de_otra_rutina()
    {
        var (persona, id, _) = await gimnasio.Nueva();
        var rutina = await gimnasio.Rutina("Fuerza total");
        await gimnasio.Asignar(rutina, id);
        var ids = await gimnasio.Datos(db => db.Ejercicios.ToDictionaryAsync(e => e.Nombre, e => e.Id));
        var ruta = $"/Progreso/Entrenar/{rutina}";
        (string, string)[] Sesion(string fecha, string ejercicio) => [("Fecha", fecha), ("Ejercicios[0].EjercicioId", $"{ids[ejercicio]}"), ("Ejercicios[0].Hecho", "true"), ("Ejercicios[0].Series", "4"), ("Ejercicios[0].Repeticiones", "6")];

        Assert.Equal(HttpStatusCode.OK, (await persona.Enviar(ruta, ruta, Sesion("2099-01-01", "Sentadilla"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await persona.Enviar(ruta, ruta, Sesion(Hoy, "Peso muerto"))).StatusCode);
        Assert.False(await gimnasio.Datos(db => db.Progresos.AnyAsync(p => p.ClienteId == id)));
    }

    [Fact]
    public async Task Los_datos_descargados_no_ejecutan_formulas_en_Excel()
    {
        var (persona, id, _) = await gimnasio.Nueva();
        var rutina = await gimnasio.Rutina("Fuerza total");
        await gimnasio.Datos(async db =>
        {
            db.Add(new ProgresoEntrenamiento { ClienteId = id, RutinaId = rutina, EjercicioId = await db.Ejercicios.MinAsync(e => e.Id), Fecha = DateTime.Today, SeriesRealizadas = 3, Repeticiones = 8, PesoUsadoKg = 62.5m, Notas = "=HYPERLINK(\"http://x\")" });
            return await db.SaveChangesAsync();
        });
        var csv = await persona.Leer("/Progreso/Exportar");

        Assert.Contains("\"'=HYPERLINK(\"\"http://x\"\")\"", csv);
        Assert.Contains(";62,5;", csv);
    }

    // ── Rutinas y catálogo ──

    [Fact]
    public async Task Un_entrenador_crea_la_rutina_la_asigna_y_el_cliente_la_ve()
    {
        var (entrenador, _, _) = await gimnasio.Nueva(Roles.Entrenador);
        var (cliente, clienteId, _) = await gimnasio.Nueva();
        var ids = await gimnasio.Datos(db => db.Ejercicios.OrderBy(e => e.Id).Take(2).Select(e => e.Id).ToListAsync());
        var nombre = $"Rutina {Guid.NewGuid():N}";
        var creada = await entrenador.Enviar("/Rutinas/Crear", "/Rutinas/Crear", ("Nombre", nombre), ("Nivel", "Avanzado"), ("DuracionEstimadaMinutos", "45"),
            ("Ejercicios[0].EjercicioId", $"{ids[1]}"), ("Ejercicios[0].Series", "5"), ("Ejercicios[0].Repeticiones", "5"), ("Ejercicios[0].DescansoSegundos", "120"),
            ("Ejercicios[1].EjercicioId", ""), ("Ejercicios[1].Series", "0"),
            ("Ejercicios[2].EjercicioId", $"{ids[0]}"), ("Ejercicios[2].Series", "3"), ("Ejercicios[2].Repeticiones", "10"), ("Ejercicios[2].DescansoSegundos", "60"));
        var id = await gimnasio.Rutina(nombre);
        Assert.Equal($"/Rutinas/Detalles/{id}", creada.Headers.Location!.OriginalString);
        Assert.Equal([ids[1], ids[0]], await gimnasio.Datos(db => db.RutinaEjercicios.Where(e => e.RutinaId == id).OrderBy(e => e.Orden).Select(e => e.EjercicioId).ToListAsync()));

        Assert.DoesNotContain(nombre, await cliente.Leer("/Rutinas"));
        await entrenador.Enviar($"/Rutinas/Detalles/{id}", $"/Rutinas/Asignar/{id}", ("clienteId", clienteId));
        Assert.Contains(nombre, await cliente.Leer("/Rutinas"));
        Assert.Contains("Nunca ha entrenado", await entrenador.Leer("/Equipo"));
    }

    [Fact]
    public async Task Un_ejercicio_repetido_da_un_mensaje_y_archivarlo_conserva_el_historial()
    {
        var laura = await gimnasio.Entrar("laura@example.com");
        var respuesta = await laura.Enviar("/Ejercicios/Crear", "/Ejercicios/Crear", ("Nombre", "Zancadas"), ("GrupoMuscular", "Piernas"));
        Assert.Contains("Ya existe un ejercicio", await respuesta.Content.ReadAsStringAsync());

        var id = await gimnasio.Datos(db => db.Ejercicios.Where(e => e.Nombre == "Zancadas").Select(e => e.Id).SingleAsync());
        await laura.Enviar("/Ejercicios", $"/Ejercicios/Archivar/{id}");
        Assert.DoesNotContain("<h2>Zancadas", await laura.Leer("/Ejercicios"));
        Assert.Contains("Zancadas", await (await gimnasio.Entrar("julian@example.com")).Leer("/Progreso/Historial"));
        await (await gimnasio.Entrar("admin@example.com")).Enviar("/Admin/Archivo", $"/Admin/RecuperarEjercicio/{id}");
        Assert.Contains("<h2>Zancadas", await laura.Leer("/Ejercicios?buscar=zancádas")); // la búsqueda no distingue tildes
    }

    [Fact]
    public async Task Las_respuestas_llevan_cabeceras_de_seguridad()
    {
        var respuesta = await gimnasio.Anonimo().Abrir("/");
        Assert.Contains("default-src 'self'", respuesta.Headers.GetValues("Content-Security-Policy").Single());
        Assert.Equal("nosniff", respuesta.Headers.GetValues("X-Content-Type-Options").Single());
    }
}
