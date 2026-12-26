using System.Security.Cryptography;
using GymYanten.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace GymYanten.Security;

/// <summary>
/// Usa el cifrado de contraseñas de ASP.NET Identity (PBKDF2 con SHA-512).
/// También reconoce el formato propio de la primera versión y lo reemplaza cuando la persona entra.
/// </summary>
public class Claves(IOptions<PasswordHasherOptions> opciones) : PasswordHasher<ApplicationUser>(opciones)
{
    private const byte FormatoAnterior = 0x02;

    public override PasswordVerificationResult VerifyHashedPassword(ApplicationUser user, string hashedPassword, string providedPassword)
    {
        var datos = Convert.FromBase64String(hashedPassword);
        if (datos is not [FormatoAnterior, ..] || datos.Length != 49)
        {
            return base.VerifyHashedPassword(user, hashedPassword, providedPassword);
        }
        var calculado = Rfc2898DeriveBytes.Pbkdf2(providedPassword, datos.AsSpan(1, 16), 100_000, HashAlgorithmName.SHA256, 32);

        return CryptographicOperations.FixedTimeEquals(calculado, datos.AsSpan(17))
            ? PasswordVerificationResult.SuccessRehashNeeded
            : PasswordVerificationResult.Failed;
    }
}
