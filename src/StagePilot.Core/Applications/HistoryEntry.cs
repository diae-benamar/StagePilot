namespace StagePilot.Core.Applications;

public enum HistoryKind
{
    Created,
    StatusChanged,
    InterviewScheduled,
    Note
}

public sealed record HistoryEntry(
    DateTimeOffset At,
    HistoryKind Kind,
    ApplicationStatus? From = null,
    ApplicationStatus? To = null,
    string? Text = null);
