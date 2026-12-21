using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using StagePilot.Core.Applications;
using StagePilot.Core.Common;
using StagePilot.Web.Infrastructure;

namespace StagePilot.Web.Pages.Applications;

public sealed class DetailsModel(
    ApplicationService applications, LocalClock clock, IOptions<StagePilotOptions> options) : AppPageModel
{
    [BindProperty(SupportsGet = true)] public Guid Id { get; set; }

    public JobApplication Application { get; private set; } = null!;
    public bool IsLate => Application.NeedsFollowUp(clock.UtcNow, options.Value.FollowUpDelay);

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (await applications.GetAsync(UserId, Id, ct) is not { } application)
        {
            return NotFound();
        }

        Application = application;
        return Page();
    }

    public Task<IActionResult> OnPostStatusAsync(ApplicationStatus status, CancellationToken ct) =>
        ApplyAsync(() => applications.ChangeStatusAsync(UserId, Id, status, ct), $"Statut mis à jour : {status.Label()}.");

    public Task<IActionResult> OnPostUndoAsync(CancellationToken ct) =>
        ApplyAsync(() => applications.UndoAsync(UserId, Id, ct), "Changement annulé.");

    public Task<IActionResult> OnPostInterviewAsync(DateTime? interviewAt, string? place, CancellationToken ct) =>
        ApplyAsync(() => interviewAt is { } at
            ? applications.ScheduleInterviewAsync(UserId, Id, clock.FromInput(at), place, ct)
            : throw new DomainException("Indiquez la date et l'heure de l'entretien."), "Entretien planifié.");

    public Task<IActionResult> OnPostNoteAsync(string? text, CancellationToken ct) =>
        ApplyAsync(() => applications.AddNoteAsync(UserId, Id, text, ct), "Note ajoutée.");

    public async Task<IActionResult> OnPostDeleteAsync(CancellationToken ct)
    {
        if (!await applications.DeleteAsync(UserId, Id, ct))
        {
            return NotFound();
        }

        Success = "Candidature supprimée.";
        return RedirectToPage("Index");
    }

    /// <summary>Exécute l'action puis redirige, pour qu'un rechargement ne renvoie pas le formulaire.</summary>
    private async Task<IActionResult> ApplyAsync(Func<Task<bool>> action, string success)
    {
        try
        {
            if (!await action())
            {
                return NotFound();
            }

            Success = success;
        }
        catch (DomainException e)
        {
            Error = e.Message;
        }

        return RedirectToPage(new { Id });
    }
}
