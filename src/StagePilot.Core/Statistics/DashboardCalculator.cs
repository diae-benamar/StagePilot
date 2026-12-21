using StagePilot.Core.Applications;

namespace StagePilot.Core.Statistics;

public sealed record MonthCount(DateOnly Month, int Count);

public sealed record SourceStats(string? Source, int Sent, int Replies);

public sealed record Dashboard(
    int Drafts,
    int Sent,
    int Replies,
    int Interviews,
    int Offers,
    double? AverageReplyDays,
    IReadOnlyList<MonthCount> SentPerMonth,
    IReadOnlyList<SourceStats> Sources,
    IReadOnlyList<JobApplication> ToFollowUp,
    IReadOnlyList<JobApplication> UpcomingInterviews)
{
    public int ReplyRate => Sent == 0 ? 0 : (int)Math.Round(100.0 * Replies / Sent);
}

/// <summary>Calcule le tableau de bord. Fonction pure : mêmes entrées, même résultat.</summary>
public static class DashboardCalculator
{
    public const int MonthsShown = 6;

    public static Dashboard Compute(
        IReadOnlyCollection<JobApplication> applications,
        DateTimeOffset now,
        TimeSpan followUpDelay,
        TimeZoneInfo timeZone)
    {
        var sent = applications.Where(a => a.SentAt is not null).ToList();
        var replied = sent.Where(a => a.FirstReplyAt is not null).ToList();

        return new Dashboard(
            Drafts: applications.Count(a => a.Status == ApplicationStatus.Draft),
            Sent: sent.Count,
            Replies: replied.Count,
            Interviews: sent.Count(a => a.HasReached(ApplicationStatus.Interview)),
            Offers: sent.Count(a => a.HasReached(ApplicationStatus.Offer)),
            AverageReplyDays: replied.Count == 0
                ? null
                : replied.Average(a => (a.FirstReplyAt!.Value - a.SentAt!.Value).TotalDays),
            SentPerMonth: CountPerMonth(sent, now, timeZone),
            Sources:
            [
                .. sent
                    .GroupBy(a => a.Details.Source, StringComparer.CurrentCultureIgnoreCase)
                    .Select(g => new SourceStats(g.Key, g.Count(), g.Count(a => a.FirstReplyAt is not null)))
                    .OrderByDescending(s => s.Sent)
                    .ThenBy(s => s.Source)
            ],
            ToFollowUp:
            [
                .. applications
                    .Where(a => a.NeedsFollowUp(now, followUpDelay))
                    .OrderBy(a => a.LastStatusChange!.At)
            ],
            UpcomingInterviews:
            [
                .. applications
                    .Where(a => a.Status == ApplicationStatus.Interview && a.InterviewAt >= now)
                    .OrderBy(a => a.InterviewAt)
            ]);
    }

    private static List<MonthCount> CountPerMonth(
        IEnumerable<JobApplication> sent, DateTimeOffset now, TimeZoneInfo timeZone)
    {
        var counts = sent
            .GroupBy(a => MonthOf(a.SentAt!.Value, timeZone))
            .ToDictionary(g => g.Key, g => g.Count());

        var current = MonthOf(now, timeZone);
        return
        [
            .. Enumerable.Range(1 - MonthsShown, MonthsShown)
                .Select(offset => current.AddMonths(offset))
                .Select(month => new MonthCount(month, counts.GetValueOrDefault(month)))
        ];
    }

    private static DateOnly MonthOf(DateTimeOffset date, TimeZoneInfo timeZone)
    {
        var local = TimeZoneInfo.ConvertTime(date, timeZone);
        return new DateOnly(local.Year, local.Month, 1);
    }
}
