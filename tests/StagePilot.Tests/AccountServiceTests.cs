using StagePilot.Core.Accounts;
using StagePilot.Core.Common;
using StagePilot.Infrastructure;
using static StagePilot.Tests.TestData;

namespace StagePilot.Tests;

public sealed class AccountServiceTests : IDisposable
{
    private const string Password = "un-mot-de-passe";

    private readonly TemporaryDirectory _directory = new();
    private readonly AccountService _accounts;

    public AccountServiceTests() => _accounts = new AccountService(
        new JsonUserRepository(_directory.Path), new IdentityPasswordHasher(), new FixedTime(Now));

    public void Dispose() => _directory.Dispose();

    [Fact]
    public async Task A_registered_user_can_sign_in_whatever_the_email_case()
    {
        var user = await _accounts.RegisterAsync("Lina", "Lina@exemple.ma", Password);

        Assert.Equal(user.Id, (await _accounts.AuthenticateAsync(" LINA@exemple.ma ", Password))?.Id);
    }

    [Fact]
    public async Task Wrong_password_or_unknown_email_is_refused()
    {
        await _accounts.RegisterAsync("Lina", "lina@exemple.ma", Password);

        Assert.Null(await _accounts.AuthenticateAsync("lina@exemple.ma", "autre-mot-de-passe"));
        Assert.Null(await _accounts.AuthenticateAsync("inconnue@exemple.ma", Password));
    }

    [Fact]
    public async Task The_password_is_never_stored_in_clear()
    {
        await _accounts.RegisterAsync("Lina", "lina@exemple.ma", Password);

        Assert.DoesNotContain(Password, await File.ReadAllTextAsync(Path.Combine(_directory.Path, "users.json")));
    }

    [Fact]
    public async Task An_email_can_only_be_used_once()
    {
        await _accounts.RegisterAsync("Lina", "lina@exemple.ma", Password);

        await Assert.ThrowsAsync<DomainException>(() => _accounts.RegisterAsync("Autre", "LINA@exemple.ma", Password));
    }

    [Theory]
    [InlineData("", "lina@exemple.ma", Password)]
    [InlineData("Lina", "pas-un-email", Password)]
    [InlineData("Lina", "lina@exemple.ma", "court")]
    public async Task Invalid_registrations_are_refused(string name, string email, string password) =>
        await Assert.ThrowsAsync<DomainException>(() => _accounts.RegisterAsync(name, email, password));
}
