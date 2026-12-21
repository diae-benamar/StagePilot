using StagePilot.Core.Applications;
using StagePilot.Core.Statistics;
using static StagePilot.Tests.TestData;

namespace StagePilot.Tests;

public class DashboardCalculatorTests
{
    private static Dashboard Compute(params JobApplication[] applications) =>
        DashboardCalculator.Compute(applications, Now, TimeSpan.FromDays(10), TimeZoneInfo.Utc);

    [Fact]
    public void Empty_dashboard_has_no_average_and_a_zero_rate()
    {
        var dashboard = Compute();

        Assert.Equal(0, dashboard.ReplyRate);
        Assert.Null(dashboard.AverageReplyDays);
        Assert.Equal(DashboardCalculator.MonthsShown, dashboard.SentPerMonth.Count);
    }

    [Fact]
    public void Reply_rate_ignores_drafts_and_withdrawn_applications_are_not_replies()
    {
        var rejected = SentDaysAgo(20);
        rejected.ChangeStatus(ApplicationStatus.Rejected, Now.AddDays(-10));
        var withdrawn = SentDaysAgo(20);
        withdrawn.ChangeStatus(ApplicationStatus.Withdrawn, Now);

        var dashboard = Compute(Draft(), rejected, withdrawn, SentDaysAgo(1), SentDaysAgo(2));

        Assert.Equal(1, dashboard.Drafts);
        Assert.Equal(4, dashboard.Sent);
        Assert.Equal(1, dashboard.Replies);
        Assert.Equal(25, dashboard.ReplyRate);
        Assert.Equal(10, dashboard.AverageReplyDays!.Value, precision: 5);
    }

    [Fact]
    public void An_interview_still_counts_after_a_refusal()
    {
        var application = SentDaysAgo(20);
        application.ChangeStatus(ApplicationStatus.Interview, Now.AddDays(-10));
        application.ChangeStatus(ApplicationStatus.Rejected, Now);

        Assert.Equal(1, Compute(application).Interviews);
    }

    [Fact]
    public void Months_are_listed_in_order_even_when_empty()
    {
        var months = Compute(SentDaysAgo(1), SentDaysAgo(2), SentDaysAgo(40)).SentPerMonth;

        Assert.Equal(new DateOnly(2025, 10, 1), months[0].Month);
        Assert.Equal(new MonthCount(new DateOnly(2026, 2, 1), 1), months[4]);
        Assert.Equal(new MonthCount(new DateOnly(2026, 3, 1), 2), months[5]);
        Assert.Equal(0, months[3].Count);
    }

    [Fact]
    public void Sources_are_grouped_without_case_sensitivity()
    {
        var sources = Compute(
            SentDaysAgo(1, "LinkedIn"), SentDaysAgo(2, "linkedin"), SentDaysAgo(3, "Forum")).Sources;

        Assert.Equal(2, sources.Count);
        Assert.Equal(2, sources[0].Sent);
    }

    [Fact]
    public void Follow_ups_start_with_the_oldest_contact()
    {
        var recent = SentDaysAgo(12);
        var oldest = SentDaysAgo(30);

        var dashboard = Compute(recent, SentDaysAgo(2), oldest);

        Assert.Equal([oldest, recent], dashboard.ToFollowUp);
    }

    [Fact]
    public void Past_interviews_are_not_upcoming()
    {
        var past = SentDaysAgo(20);
        past.ScheduleInterview(Now.AddDays(-1), null, Now.AddDays(-5));
        var upcoming = SentDaysAgo(20);
        upcoming.ScheduleInterview(Now.AddDays(1), null, Now.AddDays(-5));

        Assert.Equal([upcoming], Compute(past, upcoming).UpcomingInterviews);
    }
}
