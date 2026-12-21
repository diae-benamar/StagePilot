using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using StagePilot.Core.Accounts;
using StagePilot.Web.Infrastructure;

namespace StagePilot.Web.Pages.Account;

[EnableRateLimiting(RateLimits.Accounts)]
public sealed class RegisterModel(AccountService accounts) : AppPageModel
{
    [BindProperty] public string? DisplayName { get; set; }
    [BindProperty] public string? Email { get; set; }
    [BindProperty] public string? Password { get; set; }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        User? user = null;
        if (!await TryAsync(async () => user = await accounts.RegisterAsync(DisplayName, Email, Password, ct)))
        {
            return Page();
        }

        await HttpContext.SignInAsync(user!);
        return RedirectToPage("/Dashboard");
    }
}
