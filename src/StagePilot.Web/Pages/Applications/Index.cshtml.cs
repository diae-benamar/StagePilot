using System.Text;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using StagePilot.Core.Applications;
using StagePilot.Web.Infrastructure;

namespace StagePilot.Web.Pages.Applications;

/// <param name="DropStatus">Statut donné à une carte déposée ici, ou null si la colonne en regroupe plusieurs.</param>
public sealed record BoardColumn(string Title, ApplicationStatus? DropStatus, IReadOnlyList<JobApplication> Cards);

public sealed class IndexModel(
    ApplicationService applications,
    LocalClock clock,
    IAntiforgery antiforgery,
    IOptions<StagePilotOptions> options) : AppPageModel
{
    private static readonly ApplicationStatus[] OpenStatuses =
    [
        ApplicationStatus.Draft, ApplicationStatus.Sent, ApplicationStatus.FollowedUp,
        ApplicationStatus.Interview, ApplicationStatus.Offer
    ];

    [BindProperty(SupportsGet = true)] public string? Search { get; set; }

    public IReadOnlyList<BoardColumn> Board { get; private set; } = [];
    public bool IsEmpty => Board.All(c => c.Cards.Count == 0);
    public string CsrfToken { get; private set; } = "";

    public bool IsLate(JobApplication application) =>
        application.NeedsFollowUp(clock.UtcNow, options.Value.FollowUpDelay);

    public async Task OnGetAsync(CancellationToken ct)
    {
        CsrfToken = antiforgery.GetAndStoreTokens(HttpContext).RequestToken!;
        var found = await applications.SearchAsync(UserId, Search, ct);

        Board =
        [
            .. OpenStatuses.Select(s => new BoardColumn(s.Label(), s, [.. found.Where(a => a.Status == s)])),
            new BoardColumn("Terminées", null, [.. found.Where(a => StatusWorkflow.IsClosed(a.Status))])
        ];
    }

    public async Task<IActionResult> OnGetExportAsync(CancellationToken ct)
    {
        var csv = CsvExporter.Export(
            await applications.SearchAsync(UserId, ct: ct), StatusLabels.Label, clock.ToLocal);

        // La marque BOM indique à Excel que le fichier est en UTF-8, sinon les accents sont illisibles.
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray();
        return File(bytes, "text/csv", $"candidatures-{clock.Today:yyyy-MM-dd}.csv");
    }
}
