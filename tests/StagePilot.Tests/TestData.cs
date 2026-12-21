using StagePilot.Core.Applications;

namespace StagePilot.Tests;

internal static class TestData
{
    public static readonly DateTimeOffset Now = new(2026, 3, 15, 9, 0, 0, TimeSpan.Zero);
    public static readonly Guid Owner = Guid.NewGuid();

    public static ApplicationDetails Details(string company = "Atlas Logiciels", string? source = null) =>
        new() { Company = company, Position = "Stage .NET", Source = source };

    public static JobApplication Draft() => JobApplication.Create(Owner, Details(), Now);

    public static JobApplication SentDaysAgo(double days, string? source = null) =>
        JobApplication.Create(Owner, Details(source: source), Now, Now.AddDays(-days));
}

internal sealed class FixedTime(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}

/// <summary>Dossier temporaire supprimé à la fin du test.</summary>
internal sealed class TemporaryDirectory : IDisposable
{
    public string Path { get; } = Directory.CreateTempSubdirectory("stagepilot-tests-").FullName;

    public void Dispose() => Directory.Delete(Path, recursive: true);
}
