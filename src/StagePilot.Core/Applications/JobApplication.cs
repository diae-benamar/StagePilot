using System.Text.Json.Serialization;
using StagePilot.Core.Common;

namespace StagePilot.Core.Applications;

/// <summary>
/// Une candidature et son historique. Toute modification passe par une méthode,
/// ce qui garantit que l'état reste cohérent.
/// </summary>
public sealed class JobApplication
{
    public const int NoteLength = 2000;

    [JsonConstructor]
    private JobApplication(Guid id, Guid ownerId, ApplicationDetails details, DateTimeOffset createdAt)
    {
        Id = id;
        OwnerId = ownerId;
        Details = details;
        CreatedAt = createdAt;
    }

    public Guid Id { get; }
    public Guid OwnerId { get; }
    public DateTimeOffset CreatedAt { get; }

    [JsonInclude] public ApplicationDetails Details { get; private set; }
    [JsonInclude] public ApplicationStatus Status { get; private set; }
    [JsonInclude] public DateTimeOffset? SentAt { get; private set; }
    [JsonInclude] public DateTimeOffset? InterviewAt { get; private set; }
    [JsonInclude] public string? InterviewPlace { get; private set; }
    [JsonInclude] public IReadOnlyList<HistoryEntry> History { get; private set; } = [];

    /// <param name="sentAt">Date d'envoi si la candidature est déjà partie, sinon elle reste en brouillon.</param>
    public static JobApplication Create(
        Guid ownerId, ApplicationDetails details, DateTimeOffset now, DateTimeOffset? sentAt = null)
    {
        if (sentAt > now)
        {
            throw new DomainException("La date d'envoi ne peut pas être dans le futur.");
        }

        var createdAt = sentAt ?? now;
        var application = new JobApplication(Guid.NewGuid(), ownerId, details.Validated(), createdAt);
        application.Append(new HistoryEntry(createdAt, HistoryKind.Created));

        if (sentAt is not null)
        {
            application.ChangeStatus(ApplicationStatus.Sent, createdAt);
        }

        return application;
    }

    public void UpdateDetails(ApplicationDetails details) => Details = details.Validated();

    public void ChangeStatus(ApplicationStatus next, DateTimeOffset now)
    {
        if (!StatusWorkflow.CanMove(Status, next))
        {
            throw new DomainException("Ce changement de statut n'est pas possible.");
        }

        Append(new HistoryEntry(now, HistoryKind.StatusChanged, Status, next));
        if (next == ApplicationStatus.Sent)
        {
            SentAt = now;
        }

        Status = next;
    }

    public void ScheduleInterview(DateTimeOffset interviewAt, string? place, DateTimeOffset now)
    {
        place = string.IsNullOrWhiteSpace(place) ? null : place.Trim();
        if (place?.Length > ApplicationDetails.UrlLength)
        {
            throw new DomainException($"Le lieu ne doit pas dépasser {ApplicationDetails.UrlLength} caractères.");
        }

        if (Status != ApplicationStatus.Interview)
        {
            if (!StatusWorkflow.CanMove(Status, ApplicationStatus.Interview))
            {
                throw new DomainException("Un entretien ne peut pas être planifié à ce stade.");
            }

            ChangeStatus(ApplicationStatus.Interview, now);
        }

        InterviewAt = interviewAt;
        InterviewPlace = place;
        Append(new HistoryEntry(now, HistoryKind.InterviewScheduled, Text: place));
    }

    public void AddNote(string? text, DateTimeOffset now)
    {
        var trimmed = text?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            throw new DomainException("La note est vide.");
        }

        if (trimmed.Length > NoteLength)
        {
            throw new DomainException($"La note ne doit pas dépasser {NoteLength} caractères.");
        }

        Append(new HistoryEntry(now, HistoryKind.Note, Text: trimmed));
    }

    [JsonIgnore]
    public bool CanUndo => LastStatusChange is not null;

    /// <summary>Annule le dernier changement de statut, par exemple après un glisser-déposer raté.</summary>
    public void UndoLastStatusChange()
    {
        var last = LastStatusChange ?? throw new DomainException("Il n'y a aucun changement à annuler.");
        var previous = last.From!.Value;

        var history = History.ToList();
        var index = history.LastIndexOf(last);
        history.RemoveAt(index);

        if (last.To == ApplicationStatus.Interview)
        {
            // Les entretiens planifiés pendant l'étape annulée n'ont plus lieu d'être.
            history = [.. history.Take(index), .. history.Skip(index).Where(e => e.Kind != HistoryKind.InterviewScheduled)];
            InterviewAt = null;
            InterviewPlace = null;
        }

        if (last.To == ApplicationStatus.Sent)
        {
            SentAt = null;
        }

        History = history;
        Status = previous;
    }

    /// <summary>Vrai si l'entreprise n'a pas répondu depuis au moins <paramref name="delay"/>.</summary>
    public bool NeedsFollowUp(DateTimeOffset now, TimeSpan delay) =>
        StatusWorkflow.IsWaitingForReply(Status)
        && LastStatusChange is { } lastContact
        && now - lastContact.At >= delay;

    /// <summary>Date du premier retour de l'entreprise (entretien, offre ou refus), s'il y en a eu un.</summary>
    [JsonIgnore]
    public DateTimeOffset? FirstReplyAt => History
        .FirstOrDefault(e => e.To is ApplicationStatus.Interview or ApplicationStatus.Offer or ApplicationStatus.Rejected)
        ?.At;

    public bool HasReached(ApplicationStatus status) => History.Any(e => e.To == status);

    [JsonIgnore]
    public HistoryEntry? LastStatusChange => History.LastOrDefault(e => e.Kind == HistoryKind.StatusChanged);

    private void Append(HistoryEntry entry) => History = [.. History, entry];
}
