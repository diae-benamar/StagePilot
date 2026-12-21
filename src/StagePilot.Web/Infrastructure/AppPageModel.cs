using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using StagePilot.Core.Common;

namespace StagePilot.Web.Infrastructure;

public static class UserExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Aucun utilisateur connecté."));
}

/// <summary>Base des pages : identifiant de l'utilisateur et message affiché après une redirection.</summary>
public abstract class AppPageModel : PageModel
{
    [TempData] public string? Success { get; set; }
    [TempData] public string? Error { get; set; }

    protected Guid UserId => User.GetUserId();

    /// <summary>Exécute une action et transforme une règle métier non respectée en erreur de formulaire.</summary>
    protected async Task<bool> TryAsync(Func<Task> action)
    {
        if (!ModelState.IsValid)
        {
            return false;
        }

        try
        {
            await action();
            return true;
        }
        catch (DomainException e)
        {
            ModelState.AddModelError("", e.Message);
            return false;
        }
    }
}
