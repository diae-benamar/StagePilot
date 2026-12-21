using StagePilot.Core.Applications;
using StagePilot.Infrastructure;
using static StagePilot.Tests.TestData;

namespace StagePilot.Tests;

public sealed class ApplicationServiceTests : IDisposable
{
    private readonly TemporaryDirectory _directory = new();
    private readonly ApplicationService _service;

    public ApplicationServiceTests() =>
        _service = new ApplicationService(new JsonApplicationRepository(_directory.Path), new FixedTime(Now));

    public void Dispose() => _directory.Dispose();

    [Fact]
    public async Task Everything_survives_a_restart()
    {
        var created = await _service.CreateAsync(Owner, Details(source: "Forum"), Now.AddDays(-3));
        await _service.ScheduleInterviewAsync(Owner, created.Id, Now.AddDays(2), "Rabat");
        await _service.AddNoteAsync(Owner, created.Id, "Préparer le CV");

        var reopened = new ApplicationService(new JsonApplicationRepository(_directory.Path), new FixedTime(Now));
        var loaded = await reopened.GetAsync(Owner, created.Id);

        Assert.NotNull(loaded);
        Assert.Equal(created.Details, loaded.Details);
        Assert.Equal(ApplicationStatus.Interview, loaded.Status);
        Assert.Equal(created.SentAt, loaded.SentAt);
        Assert.Equal(Now.AddDays(2), loaded.InterviewAt);
        Assert.Equal(created.History[0], loaded.History[0]);
        Assert.Equal(5, loaded.History.Count);
    }

    [Fact]
    public async Task Another_user_can_neither_read_nor_change_nor_delete()
    {
        var created = await _service.CreateAsync(Owner, Details(), null);
        var stranger = Guid.NewGuid();

        Assert.Null(await _service.GetAsync(stranger, created.Id));
        Assert.Empty(await _service.SearchAsync(stranger));
        Assert.False(await _service.ChangeStatusAsync(stranger, created.Id, ApplicationStatus.Sent));
        Assert.False(await _service.DeleteAsync(stranger, created.Id));
        Assert.NotNull(await _service.GetAsync(Owner, created.Id));
    }

    [Fact]
    public async Task Search_needs_every_word_in_any_field()
    {
        await _service.CreateAsync(Owner, Details("Atlas Logiciels") with { City = "Rabat" }, null);
        await _service.CreateAsync(Owner, Details("Atlas Conseil") with { City = "Tanger" }, null);

        var found = await _service.SearchAsync(Owner, "rabat ATLAS");

        Assert.Equal("Atlas Logiciels", Assert.Single(found).Details.Company);
    }

    [Fact]
    public async Task Parallel_creations_are_all_saved()
    {
        await Task.WhenAll(Enumerable.Range(0, 25).Select(i =>
            _service.CreateAsync(Owner, Details($"Entreprise {i}"), null)));

        Assert.Equal(25, (await _service.SearchAsync(Owner)).Count);
    }
}
