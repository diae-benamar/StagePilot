using StagePilot.Core.Common;

namespace StagePilot.Core.Accounts;

public sealed class AccountService(IUserRepository users, IPasswordHasher hasher, TimeProvider time)
{
    public const int MinPasswordLength = 10;
    public const int MaxPasswordLength = 128;
    public const int MaxNameLength = 80;

    // Vérifié quand l'e-mail est inconnu, pour que la durée de réponse ne révèle pas quels comptes existent.
    private readonly Lazy<string> _decoyHash = new(() => hasher.Hash(Guid.NewGuid().ToString()));

    public async Task<User> RegisterAsync(
        string? displayName, string? email, string? password, CancellationToken ct = default)
    {
        displayName = displayName?.Trim();
        if (string.IsNullOrEmpty(displayName) || displayName.Length > MaxNameLength)
        {
            throw new DomainException($"Indiquez votre nom ({MaxNameLength} caractères au maximum).");
        }

        email = EmailAddress.Normalize(email ?? "");
        if (!EmailAddress.IsValid(email))
        {
            throw new DomainException("L'adresse e-mail n'est pas valide.");
        }

        if (password is null || password.Length is < MinPasswordLength or > MaxPasswordLength)
        {
            throw new DomainException(
                $"Le mot de passe doit contenir entre {MinPasswordLength} et {MaxPasswordLength} caractères.");
        }

        var user = new User(Guid.NewGuid(), displayName, email, hasher.Hash(password), time.GetUtcNow());
        return await users.TryAddAsync(user, ct)
            ? user
            : throw new DomainException("Un compte existe déjà avec cette adresse e-mail.");
    }

    public async Task<User?> AuthenticateAsync(string? email, string? password, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(password) || password.Length > MaxPasswordLength)
        {
            return null;
        }

        var user = await users.FindByEmailAsync(EmailAddress.Normalize(email ?? ""), ct);
        var isValid = hasher.Verify(user?.PasswordHash ?? _decoyHash.Value, password);
        return isValid ? user : null;
    }
}
