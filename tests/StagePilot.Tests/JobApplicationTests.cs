using StagePilot.Core.Applications;
using StagePilot.Core.Common;
using static StagePilot.Tests.TestData;

namespace StagePilot.Tests;

public class JobApplicationTests
{
    private static readonly TimeSpan TenDays = TimeSpan.FromDays(10);

    [Fact]
    public void Create_without_date_makes_a_draft()
    {
        var application = Draft();

        Assert.Equal(ApplicationStatus.Draft, application.Status);
        Assert.Null(application.SentAt);
    }

    [Fact]
    public void Create_with_a_date_makes_a_sent_application()
    {
        var application = SentDaysAgo(5);

        Assert.Equal(ApplicationStatus.Sent, application.Status);
        Assert.Equal(Now.AddDays(-5), application.SentAt);
    }

    [Fact]
    public void Create_rejects_a_future_date() =>
        Assert.Throws<DomainException>(() => JobApplication.Create(Owner, Details(), Now, Now.AddDays(1)));

    [Fact]
    public void Create_requires_a_company() =>
        Assert.Throws<DomainException>(() => JobApplication.Create(Owner, Details(company: "   "), Now));

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("ftp://exemple.ma/offre")]
    [InlineData("exemple.ma/offre")]
    public void OfferUrl_must_be_a_web_link(string url) =>
        Assert.Throws<DomainException>(() => (Details() with { OfferUrl = url }).Validated());

    [Fact]
    public void Details_are_trimmed_and_blank_fields_become_null()
    {
        var details = (Details(company: "  Datalya ") with { City = "  " }).Validated();

        Assert.Equal("Datalya", details.Company);
        Assert.Null(details.City);
    }

    [Fact]
    public void Forbidden_status_change_leaves_the_application_untouched()
    {
        var application = Draft();

        Assert.Throws<DomainException>(() => application.ChangeStatus(ApplicationStatus.Accepted, Now));
        Assert.Equal(ApplicationStatus.Draft, application.Status);
        Assert.Single(application.History);
    }

    [Theory]
    [InlineData(9.9, false)]
    [InlineData(10.0, true)]
    [InlineData(30.0, true)]
    public void NeedsFollowUp_after_the_delay(double daysAgo, bool expected) =>
        Assert.Equal(expected, SentDaysAgo(daysAgo).NeedsFollowUp(Now, TenDays));

    [Fact]
    public void Following_up_restarts_the_delay()
    {
        var application = SentDaysAgo(20);
        application.ChangeStatus(ApplicationStatus.FollowedUp, Now);

        Assert.False(application.NeedsFollowUp(Now.AddDays(9), TenDays));
        Assert.True(application.NeedsFollowUp(Now.AddDays(10), TenDays));
    }

    [Fact]
    public void A_note_does_not_restart_the_delay()
    {
        var application = SentDaysAgo(20);
        application.AddNote("Rappeler lundi", Now);

        Assert.True(application.NeedsFollowUp(Now, TenDays));
    }

    [Fact]
    public void Scheduling_an_interview_moves_the_application_to_that_step()
    {
        var application = SentDaysAgo(5);
        application.ScheduleInterview(Now.AddDays(2), " Rabat ", Now);

        Assert.Equal(ApplicationStatus.Interview, application.Status);
        Assert.Equal(Now.AddDays(2), application.InterviewAt);
        Assert.Equal("Rabat", application.InterviewPlace);
    }

    [Fact]
    public void An_interview_cannot_be_scheduled_on_a_draft() =>
        Assert.Throws<DomainException>(() => Draft().ScheduleInterview(Now.AddDays(2), null, Now));

    [Fact]
    public void Undoing_an_interview_clears_it_but_keeps_the_notes()
    {
        var application = SentDaysAgo(5);
        application.ScheduleInterview(Now.AddDays(2), "Rabat", Now);
        application.AddNote("Préparer les questions", Now);

        application.UndoLastStatusChange();

        Assert.Equal(ApplicationStatus.Sent, application.Status);
        Assert.Null(application.InterviewAt);
        Assert.Null(application.InterviewPlace);
        Assert.Equal(HistoryKind.Note, application.History[^1].Kind);
        Assert.DoesNotContain(application.History, e => e.Kind == HistoryKind.InterviewScheduled);
    }

    [Fact]
    public void Undoing_a_refusal_removes_the_reply()
    {
        var application = SentDaysAgo(5);
        application.ChangeStatus(ApplicationStatus.Rejected, Now);

        application.UndoLastStatusChange();

        Assert.Equal(ApplicationStatus.Sent, application.Status);
        Assert.Null(application.FirstReplyAt);
    }

    [Fact]
    public void There_is_nothing_to_undo_on_a_new_draft()
    {
        var application = Draft();

        Assert.False(application.CanUndo);
        Assert.Throws<DomainException>(application.UndoLastStatusChange);
    }
}
