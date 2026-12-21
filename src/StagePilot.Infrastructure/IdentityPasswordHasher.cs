using Microsoft.AspNetCore.Identity;
using StagePilot.Core.Accounts;

namespace StagePilot.Infrastructure;

/// <summary>Hachage PBKDF2 salé, fourni par ASP.NET Core Identity.</summary>
public sealed class IdentityPasswordHasher : IPasswordHasher
{
    // PasswordHasher n'utilise pas l'utilisateur dans son calcul : un objet vide suffit.
    private static readonly object NoUser = new();
    private readonly PasswordHasher<object> _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(NoUser, password);

    public bool Verify(string hash, string password) =>
        _hasher.VerifyHashedPassword(NoUser, hash, password) != PasswordVerificationResult.Failed;
}
