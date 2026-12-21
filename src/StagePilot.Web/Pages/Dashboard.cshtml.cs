using Microsoft.Extensions.Options;
using StagePilot.Core.Applications;
using StagePilot.Core.Statistics;
using StagePilot.Web.Infrastructure;

namespace StagePilot.Web.Pages;

public sealed class DashboardModel(
    ApplicationService applications, LocalClock clock, IOptions<StagePilotOptions> options) : AppPageModel
{
    public Dashboard Dashboard { get; private set; } = null!;
    public int FollowUpAfterDays => options.Value.FollowUpAfterDays;

    public async Task OnGetAsync(CancellationToken ct) =>
        Dashboard = DashboardCalculator.Compute(
            await applications.SearchAsync(UserId, ct: ct), clock.UtcNow, options.Value.FollowUpDelay, clock.Zone);
}
