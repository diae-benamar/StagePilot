using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace StagePilot.Web.Pages;

[ResponseCache(NoStore = true)]
[IgnoreAntiforgeryToken]
public sealed class ErrorModel : PageModel
{
    public string Heading { get; private set; } = "Une erreur est survenue";
    public string Advice { get; private set; } = "L'action n'a pas abouti. Réessayez dans un instant.";

    public void OnGet(int? code) => Describe(code);

    public void OnPost(int? code) => Describe(code);

    private void Describe(int? code)
    {
        if (code == StatusCodes.Status404NotFound)
        {
            Heading = "Page introuvable";
            Advice = "Le lien est incorrect, ou la candidature a été supprimée.";
        }
        else if (code == StatusCodes.Status400BadRequest)
        {
            Heading = "La page a expiré";
            Advice = "Rechargez la page, puis envoyez de nouveau le formulaire.";
        }
    }
}
