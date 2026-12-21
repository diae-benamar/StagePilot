using StagePilot.Core.Applications;

namespace StagePilot.Tests;

public class StatusWorkflowTests
{
    [Theory]
    [InlineData(ApplicationStatus.Draft, ApplicationStatus.Sent, true)]
    [InlineData(ApplicationStatus.Draft, ApplicationStatus.Interview, false)]
    [InlineData(ApplicationStatus.Sent, ApplicationStatus.Interview, true)]
    [InlineData(ApplicationStatus.Sent, ApplicationStatus.Accepted, false)]
    [InlineData(ApplicationStatus.FollowedUp, ApplicationStatus.FollowedUp, true)]
    [InlineData(ApplicationStatus.Offer, ApplicationStatus.Accepted, true)]
    [InlineData(ApplicationStatus.Rejected, ApplicationStatus.Sent, false)]
    public void CanMove_follows_the_workflow(ApplicationStatus from, ApplicationStatus to, bool expected) =>
        Assert.Equal(expected, StatusWorkflow.CanMove(from, to));

    [Fact]
    public void Every_status_has_its_rules()
    {
        foreach (var status in Enum.GetValues<ApplicationStatus>())
        {
            Assert.NotNull(StatusWorkflow.NextStatuses(status));
        }
    }
}
