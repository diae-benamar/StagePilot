using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using StagePilot.Core.Accounts;
using StagePilot.Web.Infrastructure;

namespace StagePilot.Web.Pages.Account;

[EnableRateLimiting(RateLimits.Accounts)]
public sealed class LoginModel(AccountService accounts, IOptions<StagePilotOptions> options) : AppPageModel
{
    [BindProperty] public string? Email { get; set; }
    [BindProperty] public string? Password { get; set; }
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }

    public bool ShowDemo => options.Value.DemoAccount;

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        var user = await accounts.AuthenticateAsync(Email, Password, ct);
        if (user is null)
        {
            ModelState.AddModelError("", "E-mail ou mot de passe incorrect.");
            return Page();
        }

        await HttpContext.SignInAsync(user);

        // IsLocalUrl empêche de rediriger vers un autre site après la connexion.
        return Url.IsLocalUrl(ReturnUrl) ? LocalRedirect(ReturnUrl) : RedirectToPage("/Dashboard");
    }
}
