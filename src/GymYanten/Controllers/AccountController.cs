using GymYanten.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GymYanten.Controllers;

public class AccountController(UserManager<ApplicationUser> usuarios, SignInManager<ApplicationUser> entrada, ILogger<AccountController> registro) : Controller
{
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl) => View(new LoginFormulario { ReturnUrl = returnUrl });

    [HttpPost, AllowAnonymous, EnableRateLimiting("entrada")]
    public async Task<IActionResult> Login(LoginFormulario datos)
    {
        if (!ModelState.IsValid)
        {
            return View(datos);
        }
        var resultado = await entrada.PasswordSignInAsync(datos.Email.Trim(), datos.Password, datos.Recordarme, lockoutOnFailure: true);
        if (resultado.Succeeded)
        {
            return LocalRedirect(Url.IsLocalUrl(datos.ReturnUrl) ? datos.ReturnUrl : "/");
        }
        registro.LogWarning("Entrada rechazada desde {Ip}: {Motivo}", HttpContext.Connection.RemoteIpAddress, resultado);
        // El mismo mensaje en todos los casos, para no revelar qué correos tienen cuenta
        ModelState.AddModelError("", "El correo o la contraseña no coinciden. Tras cinco intentos, la cuenta se bloquea 15 minutos.");
        return View(datos);
    }

    [AllowAnonymous]
    public IActionResult Registro() => View(new CuentaNuevaFormulario());

    [HttpPost, AllowAnonymous, EnableRateLimiting("entrada")]
    public async Task<IActionResult> Registro(CuentaNuevaFormulario datos)
    {
        if (ModelState.IsValid)
        {
            var usuario = new ApplicationUser { UserName = datos.Email, Email = datos.Email, Nombre = datos.Nombre, Apellido = datos.Apellido, Telefono = datos.Telefono };
            var resultado = await usuarios.CreateAsync(usuario, datos.Password);
            if (resultado.Succeeded)
            {
                await usuarios.AddToRoleAsync(usuario, Roles.Cliente); // siempre cliente, envíe lo que envíe
                await entrada.SignInAsync(usuario, isPersistent: false);
                TempData["Aviso"] = "Tu cuenta está lista.";
                return RedirectToAction("Index", "Rutinas");
            }
            this.Agregar(resultado);
        }
        return View(datos);
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await entrada.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public async Task<IActionResult> Perfil()
    {
        var yo = (await usuarios.GetUserAsync(User))!;
        return View(new PersonaFormulario { Nombre = yo.Nombre, Apellido = yo.Apellido, Telefono = yo.Telefono });
    }

    [HttpPost]
    public async Task<IActionResult> Perfil(PersonaFormulario datos)
    {
        if (!ModelState.IsValid)
        {
            return View(datos);
        }
        var yo = (await usuarios.GetUserAsync(User))!;
        (yo.Nombre, yo.Apellido, yo.Telefono) = (datos.Nombre, datos.Apellido, datos.Telefono);
        await usuarios.UpdateAsync(yo);
        TempData["Aviso"] = "Datos guardados.";
        return RedirectToAction(nameof(Perfil));
    }

    public IActionResult Clave() => View(new ClaveFormulario());

    [HttpPost, EnableRateLimiting("entrada")]
    public async Task<IActionResult> Clave(ClaveFormulario datos)
    {
        if (ModelState.IsValid)
        {
            var yo = (await usuarios.GetUserAsync(User))!;
            var resultado = await usuarios.ChangePasswordAsync(yo, datos.Actual, datos.Nueva);
            if (resultado.Succeeded)
            {
                await entrada.RefreshSignInAsync(yo); // las demás sesiones quedan cerradas
                TempData["Aviso"] = "Contraseña cambiada. Cerramos tus otras sesiones.";
                return RedirectToAction(nameof(Perfil));
            }
            this.Agregar(resultado);
        }
        return View(datos);
    }
}

internal static class ErroresDeIdentity
{
    public static void Agregar(this Controller controlador, IdentityResult resultado)
    {
        foreach (var mensaje in resultado.Errors.Select(e => e.Description).Distinct())
        {
            controlador.ModelState.AddModelError("", mensaje);
        }
    }
}
