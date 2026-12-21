using StagePilot.Core.Applications;

namespace StagePilot.Infrastructure;

public sealed class JsonApplicationRepository(string dataDirectory) : IApplicationRepository
{
    private readonly JsonCollection<JobApplication> _applications =
        new(Path.Combine(dataDirectory, "applications.json"));

    public async Task<IReadOnlyList<JobApplication>> ListByOwnerAsync(Guid ownerId, CancellationToken ct = default) =>
        (await _applications.ReadAsync(ct)).FindAll(a => a.OwnerId == ownerId);

    public async Task<JobApplication?> FindAsync(Guid id, CancellationToken ct = default) =>
        (await _applications.ReadAsync(ct)).Find(a => a.Id == id);

    public Task SaveAsync(JobApplication application, CancellationToken ct = default) =>
        _applications.UpdateAsync(items =>
        {
            var index = items.FindIndex(a => a.Id == application.Id);
            if (index < 0)
            {
                items.Add(application);
            }
            else
            {
                items[index] = application;
            }

            return true;
        }, ct);

    public Task DeleteAsync(Guid id, CancellationToken ct = default) =>
        _applications.UpdateAsync(items => items.RemoveAll(a => a.Id == id) > 0, ct);
}
