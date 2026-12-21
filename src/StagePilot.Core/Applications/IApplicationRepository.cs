namespace StagePilot.Core.Applications;

public interface IApplicationRepository
{
    Task<IReadOnlyList<JobApplication>> ListByOwnerAsync(Guid ownerId, CancellationToken ct = default);
    Task<JobApplication?> FindAsync(Guid id, CancellationToken ct = default);
    Task SaveAsync(JobApplication application, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
