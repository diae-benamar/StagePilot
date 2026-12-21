using Microsoft.AspNetCore.Mvc;
using StagePilot.Core.Applications;
using StagePilot.Web.Infrastructure;

namespace StagePilot.Web.Pages.Applications;

public sealed class CreateModel(ApplicationService applications, LocalClock clock) : AppPageModel
{
    [BindProperty] public ApplicationForm Form { get; set; } = new();
    [BindProperty] public DateOnly? SentOn { get; set; }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        JobApplication? created = null;
        var succeeded = await TryAsync(async () =>
            created = await applications.CreateAsync(UserId, Form.ToDetails(), SentAt(), ct));

        if (!succeeded)
        {
            return Page();
        }

        Success = "Candidature ajoutée.";
        return RedirectToPage("Details", new { created!.Id });
    }

    // Aujourd'hui : l'heure actuelle. Un autre jour : midi, car seule la date est connue.
    private DateTimeOffset? SentAt() => SentOn switch
    {
        null => null,
        { } day when day == clock.Today => clock.UtcNow,
        { } day => clock.FromInput(day.ToDateTime(new TimeOnly(12, 0)))
    };
}
