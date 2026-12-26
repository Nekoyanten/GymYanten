using GymYanten.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymYanten.Controllers;

[AllowAnonymous]
public class HomeController : Controller
{
    /// <summary>Quien ya entró va directo a su trabajo: las rutinas o el equipo.</summary>
    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return View();
        }
        return RedirectToAction("Index", User.IsInRole(Roles.Cliente) ? "Rutinas" : "Equipo");
    }

    public IActionResult Ayuda() => View();

    [IgnoreAntiforgeryToken]
    public IActionResult Aviso(int id)
    {
        Response.StatusCode = id is >= 400 and < 600 ? id : 404;
        return View(id switch
        {
            400 => ("El formulario venció", "Vuelve a la página anterior, recárgala y envíalo de nuevo."),
            403 => ("No tienes permiso", "Esta parte es para otro tipo de cuenta."),
            429 => ("Demasiados intentos", "Espera un minuto y prueba otra vez."),
            >= 500 => ("Algo falló", "No se guardó el último cambio. Intenta de nuevo en un momento."),
            _ => ("No encontramos esa página", "Puede que se haya movido o que no sea tuya."),
        });
    }
}
