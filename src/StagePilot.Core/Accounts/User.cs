namespace StagePilot.Core.Accounts;

public sealed record User(Guid Id, string DisplayName, string Email, string PasswordHash, DateTimeOffset CreatedAt);

public interface IUserRepository
{
    Task<User?> FindByEmailAsync(string email, CancellationToken ct = default);

    /// <returns>Faux si l'adresse e-mail est déjà utilisée.</returns>
    Task<bool> TryAddAsync(User user, CancellationToken ct = default);
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string hash, string password);
}
