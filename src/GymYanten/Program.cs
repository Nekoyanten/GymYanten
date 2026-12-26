using System.Globalization;
using System.Threading.RateLimiting;
using GymYanten.Data;
using GymYanten.Models;
using GymYanten.Security;
using GymYanten.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("es-CO");
var builder = WebApplication.CreateBuilder(args);
var servicios = builder.Services;
builder.WebHost.ConfigureKestrel(kestrel => kestrel.AddServerHeader = false);

servicios.AddDbContext<ApplicationDbContext>(opciones => opciones.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"), sql => sql.EnableRetryOnFailure()));
servicios.AddHttpContextAccessor();
servicios.AddSingleton(TimeProvider.System);
servicios.AddSingleton<Calendario>();
servicios.AddScoped<Acceso>();

// ── Cuentas ──
servicios.AddScoped<IPasswordHasher<ApplicationUser>, Claves>();
servicios.Configure<PasswordHasherOptions>(opciones => opciones.IterationCount = 210_000);
servicios.AddIdentity<ApplicationUser, IdentityRole>(opciones =>
    {
        // Una frase larga protege más que una palabra corta con símbolos
        opciones.Password.RequiredLength = 10;
        opciones.Password.RequireDigit = opciones.Password.RequireLowercase = opciones.Password.RequireUppercase = opciones.Password.RequireNonAlphanumeric = false;
        opciones.User.RequireUniqueEmail = true;
        opciones.Lockout.MaxFailedAccessAttempts = 5;
        opciones.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager<Entrada>()
    .AddErrorDescriber<MensajesDeIdentity>()
    .AddDefaultTokenProviders();
// Revisa la cuenta en cada visita: desactivar a alguien o cambiar su rol se nota de inmediato
servicios.Configure<SecurityStampValidatorOptions>(opciones => opciones.ValidationInterval = TimeSpan.Zero);
servicios.ConfigureApplicationCookie(opciones =>
{
    opciones.LoginPath = "/Account/Login";
    opciones.AccessDeniedPath = "/Home/Aviso/403";
    opciones.ExpireTimeSpan = TimeSpan.FromHours(8);
    opciones.Cookie.HttpOnly = true;
    opciones.Cookie.SameSite = SameSiteMode.Lax;
});

// Sin una regla propia, toda página exige haber entrado
servicios.AddAuthorizationBuilder().SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
servicios.AddRateLimiter(opciones =>
{
    opciones.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    opciones.AddPolicy("entrada", http => RateLimitPartition.GetFixedWindowLimiter(http.Connection.RemoteIpAddress?.ToString() ?? "",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = builder.Configuration.GetValue("IntentosPorMinuto", 10), Window = TimeSpan.FromMinutes(1) }));
});
servicios.AddControllersWithViews(opciones => opciones.Filters.Add<AutoValidateAntiforgeryTokenAttribute>())
    .AddViewOptions(opciones => opciones.HtmlHelperOptions.ClientValidationEnabled = false); // basta la del navegador; el servidor siempre revisa

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Aviso/500");
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/Home/Aviso/{0}");
app.Use((http, siguiente) =>
{
    var cabeceras = http.Response.Headers;
    cabeceras.ContentSecurityPolicy = "default-src 'self'; img-src 'self' data:; object-src 'none'; base-uri 'none'; form-action 'self'; frame-ancestors 'none'";
    cabeceras.XContentTypeOptions = "nosniff";
    cabeceras["Referrer-Policy"] = "same-origin";
    return siguiente();
});
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");

using (var alcance = app.Services.CreateScope())
{
    await Inicio.Preparar(alcance.ServiceProvider);
}

app.Run();

public partial class Program; // visible para las pruebas
