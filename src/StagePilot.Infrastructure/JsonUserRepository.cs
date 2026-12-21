using StagePilot.Core.Accounts;

namespace StagePilot.Infrastructure;

public sealed class JsonUserRepository(string dataDirectory) : IUserRepository
{
    private readonly JsonCollection<User> _users = new(Path.Combine(dataDirectory, "users.json"));

    public async Task<User?> FindByEmailAsync(string email, CancellationToken ct = default) =>
        (await _users.ReadAsync(ct)).Find(u => u.Email == email);

    public Task<bool> TryAddAsync(User user, CancellationToken ct = default) =>
        _users.UpdateAsync(items =>
        {
            if (items.Exists(u => u.Email == user.Email))
            {
                return false;
            }

            items.Add(user);
            return true;
        }, ct);
}
