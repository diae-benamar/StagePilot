namespace StagePilot.Core.Applications;

public enum ApplicationStatus
{
    Draft,
    Sent,
    FollowedUp,
    Interview,
    Offer,
    Accepted,
    Rejected,
    Withdrawn
}

/// <summary>Règles de passage d'un statut à un autre.</summary>
public static class StatusWorkflow
{
    private static readonly Dictionary<ApplicationStatus, ApplicationStatus[]> Transitions = new()
    {
        [ApplicationStatus.Draft] = [ApplicationStatus.Sent, ApplicationStatus.Withdrawn],
        [ApplicationStatus.Sent] =
        [
            ApplicationStatus.FollowedUp, ApplicationStatus.Interview, ApplicationStatus.Offer,
            ApplicationStatus.Rejected, ApplicationStatus.Withdrawn
        ],
        // Une candidature peut être relancée plusieurs fois.
        [ApplicationStatus.FollowedUp] =
        [
            ApplicationStatus.FollowedUp, ApplicationStatus.Interview, ApplicationStatus.Offer,
            ApplicationStatus.Rejected, ApplicationStatus.Withdrawn
        ],
        [ApplicationStatus.Interview] =
            [ApplicationStatus.Offer, ApplicationStatus.Rejected, ApplicationStatus.Withdrawn],
        [ApplicationStatus.Offer] =
            [ApplicationStatus.Accepted, ApplicationStatus.Rejected, ApplicationStatus.Withdrawn],
        [ApplicationStatus.Accepted] = [],
        [ApplicationStatus.Rejected] = [],
        [ApplicationStatus.Withdrawn] = []
    };

    public static IReadOnlyList<ApplicationStatus> NextStatuses(ApplicationStatus from) => Transitions[from];

    public static bool CanMove(ApplicationStatus from, ApplicationStatus to) => Transitions[from].Contains(to);

    public static bool IsClosed(ApplicationStatus status) => Transitions[status].Length == 0;

    public static bool IsWaitingForReply(ApplicationStatus status) =>
        status is ApplicationStatus.Sent or ApplicationStatus.FollowedUp;
}
