namespace StagePilot.Core.Applications;

/// <summary>
/// Cas d'usage sur les candidatures. Chaque méthode reçoit l'identifiant du propriétaire :
/// la candidature d'un autre utilisateur se comporte comme si elle n'existait pas.
/// </summary>
public sealed class ApplicationService(IApplicationRepository repository, TimeProvider time)
{
    public async Task<IReadOnlyList<JobApplication>> SearchAsync(
        Guid ownerId, string? search = null, CancellationToken ct = default)
    {
        var applications = await repository.ListByOwnerAsync(ownerId, ct);
        var terms = (search ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);

        return
        [
            .. applications
                .Where(a => terms.All(term => Matches(a.Details, term)))
                .OrderByDescending(a => a.LastStatusChange?.At ?? a.CreatedAt)
        ];
    }

    public async Task<JobApplication?> GetAsync(Guid ownerId, Guid id, CancellationToken ct = default)
    {
        var application = await repository.FindAsync(id, ct);
        return application?.OwnerId == ownerId ? application : null;
    }

    public async Task<JobApplication> CreateAsync(
        Guid ownerId, ApplicationDetails details, DateTimeOffset? sentAt, CancellationToken ct = default)
    {
        var application = JobApplication.Create(ownerId, details, time.GetUtcNow(), sentAt);
        await repository.SaveAsync(application, ct);
        return application;
    }

    public Task<bool> UpdateDetailsAsync(
        Guid ownerId, Guid id, ApplicationDetails details, CancellationToken ct = default) =>
        ModifyAsync(ownerId, id, a => a.UpdateDetails(details), ct);

    public Task<bool> ChangeStatusAsync(
        Guid ownerId, Guid id, ApplicationStatus next, CancellationToken ct = default) =>
        ModifyAsync(ownerId, id, a => a.ChangeStatus(next, time.GetUtcNow()), ct);

    public Task<bool> ScheduleInterviewAsync(
        Guid ownerId, Guid id, DateTimeOffset at, string? place, CancellationToken ct = default) =>
        ModifyAsync(ownerId, id, a => a.ScheduleInterview(at, place, time.GetUtcNow()), ct);

    public Task<bool> AddNoteAsync(Guid ownerId, Guid id, string? text, CancellationToken ct = default) =>
        ModifyAsync(ownerId, id, a => a.AddNote(text, time.GetUtcNow()), ct);

    public Task<bool> UndoAsync(Guid ownerId, Guid id, CancellationToken ct = default) =>
        ModifyAsync(ownerId, id, a => a.UndoLastStatusChange(), ct);

    public async Task<bool> DeleteAsync(Guid ownerId, Guid id, CancellationToken ct = default)
    {
        if (await GetAsync(ownerId, id, ct) is null)
        {
            return false;
        }

        await repository.DeleteAsync(id, ct);
        return true;
    }

    /// <returns>Faux si la candidature n'existe pas pour cet utilisateur.</returns>
    private async Task<bool> ModifyAsync(
        Guid ownerId, Guid id, Action<JobApplication> change, CancellationToken ct)
    {
        var application = await GetAsync(ownerId, id, ct);
        if (application is null)
        {
            return false;
        }

        change(application);
        await repository.SaveAsync(application, ct);
        return true;
    }

    private static bool Matches(ApplicationDetails details, string term) =>
        new[] { details.Company, details.Position, details.City, details.Source, details.ContactName }
            .Any(field => field?.Contains(term, StringComparison.CurrentCultureIgnoreCase) == true);
}
