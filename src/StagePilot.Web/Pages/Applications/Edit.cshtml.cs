using Microsoft.AspNetCore.Mvc;
using StagePilot.Core.Applications;
using StagePilot.Web.Infrastructure;

namespace StagePilot.Web.Pages.Applications;

public sealed class EditModel(ApplicationService applications) : AppPageModel
{
    [BindProperty(SupportsGet = true)] public Guid Id { get; set; }
    [BindProperty] public ApplicationForm Form { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (await applications.GetAsync(UserId, Id, ct) is not { } application)
        {
            return NotFound();
        }

        Form = ApplicationForm.From(application.Details);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        var found = false;
        if (!await TryAsync(async () => found = await applications.UpdateDetailsAsync(UserId, Id, Form.ToDetails(), ct)))
        {
            return Page();
        }

        if (!found)
        {
            return NotFound();
        }

        Success = "Modifications enregistrées.";
        return RedirectToPage("Details", new { Id });
    }
}
