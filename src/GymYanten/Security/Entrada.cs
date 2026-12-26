using GymYanten.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace GymYanten.Security;

/// <summary>Una cuenta desactivada no puede entrar, aunque la contraseña sea correcta.</summary>
public class Entrada(
    UserManager<ApplicationUser> usuarios, IHttpContextAccessor contexto, IUserClaimsPrincipalFactory<ApplicationUser> permisos,
    IOptions<IdentityOptions> opciones, ILogger<SignInManager<ApplicationUser>> registro, IAuthenticationSchemeProvider esquemas,
    IUserConfirmation<ApplicationUser> confirmacion)
    : SignInManager<ApplicationUser>(usuarios, contexto, permisos, opciones, registro, esquemas, confirmacion)
{
    public override async Task<bool> CanSignInAsync(ApplicationUser user) => user.Activo && await base.CanSignInAsync(user);
}

/// <summary>Los mensajes de Identity, en español.</summary>
public class MensajesDeIdentity : IdentityErrorDescriber
{
    public override IdentityError DuplicateUserName(string userName) => new() { Code = nameof(DuplicateUserName), Description = "Ya hay una cuenta con ese correo." };
    public override IdentityError DuplicateEmail(string email) => new() { Code = nameof(DuplicateEmail), Description = "Ya hay una cuenta con ese correo." };
    public override IdentityError InvalidUserName(string? userName) => new() { Code = nameof(InvalidUserName), Description = "El correo tiene caracteres que no se permiten." };
    public override IdentityError InvalidEmail(string? email) => new() { Code = nameof(InvalidEmail), Description = "Escribe un correo válido." };
    public override IdentityError PasswordTooShort(int length) => new() { Code = nameof(PasswordTooShort), Description = $"La contraseña debe tener al menos {length} letras." };
    public override IdentityError PasswordMismatch() => new() { Code = nameof(PasswordMismatch), Description = "La contraseña actual no es correcta." };
}
