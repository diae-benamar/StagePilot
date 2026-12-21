using Microsoft.AspNetCore.Antiforgery;
using Microsoft.Extensions.Options;
using StagePilot.Core.Applications;
using StagePilot.Core.Common;
using StagePilot.Core.Statistics;
using StagePilot.Web.Infrastructure;

namespace StagePilot.Web.Api;

public sealed record ApplicationDto(
    Guid Id,
    string Company,
    string Position,
    string? City,
    string? Source,
    string? OfferUrl,
    ApplicationStatus Status,
    IReadOnlyList<ApplicationStatus> NextStatuses,
    DateTimeOffset? SentAt,
    DateTimeOffset? InterviewAt,
    bool NeedsFollowUp);

public sealed record StatsDto(
    int Drafts, int Sent, int Replies, int ReplyRate, int Interviews, int Offers, double? AverageReplyDays, int ToFollowUp);

public sealed record ChangeStatusRequest(ApplicationStatus Status);

public static class ApplicationsApi
{
    public static void MapApplicationsApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api").RequireAuthorization();

        api.MapGet("/applications", async (
            string? search, HttpContext http, ApplicationService service, LocalClock clock,
            IOptions<StagePilotOptions> options, CancellationToken ct) =>
        {
            var applications = await service.SearchAsync(http.User.GetUserId(), search, ct);
            return TypedResults.Ok(applications.Select(a => ToDto(a, clock.UtcNow, options.Value)));
        });

        api.MapGet("/applications/{id:guid}", async Task<IResult> (
            Guid id, HttpContext http, ApplicationService service, LocalClock clock,
            IOptions<StagePilotOptions> options, CancellationToken ct) =>
            await service.GetAsync(http.User.GetUserId(), id, ct) is { } application
                ? TypedResults.Ok(ToDto(application, clock.UtcNow, options.Value))
                : TypedResults.Problem("Candidature introuvable.", statusCode: StatusCodes.Status404NotFound));

        api.MapPatch("/applications/{id:guid}/status", async Task<IResult> (
            Guid id, ChangeStatusRequest request, HttpContext http, ApplicationService service, CancellationToken ct) =>
        {
            try
            {
                return await service.ChangeStatusAsync(http.User.GetUserId(), id, request.Status, ct)
                    ? TypedResults.NoContent()
                    : TypedResults.Problem("Candidature introuvable.", statusCode: StatusCodes.Status404NotFound);
            }
            catch (DomainException e)
            {
                return TypedResults.Problem(e.Message, statusCode: StatusCodes.Status409Conflict);
            }
        }).AddEndpointFilter(RequireAntiforgeryToken);

        api.MapGet("/stats", async (
            HttpContext http, ApplicationService service, LocalClock clock,
            IOptions<StagePilotOptions> options, CancellationToken ct) =>
        {
            var applications = await service.SearchAsync(http.User.GetUserId(), ct: ct);
            var d = DashboardCalculator.Compute(applications, clock.UtcNow, options.Value.FollowUpDelay, clock.Zone);
            return TypedResults.Ok(new StatsDto(
                d.Drafts, d.Sent, d.Replies, d.ReplyRate, d.Interviews, d.Offers, d.AverageReplyDays, d.ToFollowUp.Count));
        });
    }

    private static ApplicationDto ToDto(JobApplication a, DateTimeOffset now, StagePilotOptions options) => new(
        a.Id, a.Details.Company, a.Details.Position, a.Details.City, a.Details.Source, a.Details.OfferUrl,
        a.Status, StatusWorkflow.NextStatuses(a.Status), a.SentAt, a.InterviewAt,
        a.NeedsFollowUp(now, options.FollowUpDelay));

    /// <summary>L'API utilise le cookie de session : une écriture doit donc prouver qu'elle vient du site.</summary>
    private static async ValueTask<object?> RequireAntiforgeryToken(
        EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var antiforgery = context.HttpContext.RequestServices.GetRequiredService<IAntiforgery>();
        return await antiforgery.IsRequestValidAsync(context.HttpContext)
            ? await next(context)
            : TypedResults.Problem("Jeton de sécurité absent ou expiré.", statusCode: StatusCodes.Status400BadRequest);
    }
}
