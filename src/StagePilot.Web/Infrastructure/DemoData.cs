using StagePilot.Core.Accounts;
using StagePilot.Core.Applications;

namespace StagePilot.Web.Infrastructure;

/// <summary>Compte de démonstration. Les entreprises et les contacts sont fictifs.</summary>
public static class DemoData
{
    public const string Email = "demo@stagepilot.example";
    public const string Password = "stagepilot-demo";

    public static async Task SeedAsync(IServiceProvider services)
    {
        var users = services.GetRequiredService<IUserRepository>();
        if (await users.FindByEmailAsync(Email) is not null)
        {
            return;
        }

        var user = await services.GetRequiredService<AccountService>().RegisterAsync("Compte démo", Email, Password);
        var repository = services.GetRequiredService<IApplicationRepository>();
        var now = services.GetRequiredService<TimeProvider>().GetUtcNow();

        foreach (var application in Build(user.Id, now))
        {
            await repository.SaveAsync(application);
        }
    }

    private static IEnumerable<JobApplication> Build(Guid owner, DateTimeOffset now)
    {
        DateTimeOffset DaysAgo(double days) => now.AddDays(-days);

        JobApplication New(string company, string position, string city, string source, double? sentDaysAgo) =>
            JobApplication.Create(owner, new ApplicationDetails
            {
                Company = company, Position = position, City = city, Source = source
            }, now, sentDaysAgo is { } days ? DaysAgo(days) : null);

        yield return New("Atlas Logiciels", "Stage développeuse .NET", "Casablanca", "LinkedIn", null);
        yield return New("Nour Santé", "Stage développement mobile", "Rabat", "Site de l'entreprise", null);

        yield return New("Rihla Voyages", "Stage back-end C#", "Marrakech", "LinkedIn", 3);

        var late = New("Medina Pay", "Stage ingénierie logicielle", "Casablanca", "LinkedIn", 16);
        late.AddNote("Offre partagée par une ancienne de l'école. Mentionner le projet de paiement.", DaysAgo(16));
        yield return late;

        yield return New("Oriental Énergie", "Stage applications web", "Oujda", "Forum entreprises", 12);

        var followedUp = New("Zellige Studio", "Stage full-stack", "Tanger", "Candidature spontanée", 35);
        followedUp.ChangeStatus(ApplicationStatus.FollowedUp, DaysAgo(6));
        yield return followedUp;

        var interview = New("Datalya", "Stage API et données", "Rabat", "Forum entreprises", 24);
        var slot = new DateTimeOffset(now.UtcDateTime.Date.AddDays(3).AddHours(10), TimeSpan.Zero);
        interview.ScheduleInterview(slot, "Visioconférence", DaysAgo(9));
        interview.AddNote("Préparer : injection de dépendances, tests unitaires, présentation du projet.", DaysAgo(8));
        yield return interview;

        var offer = New("Souk Digital", "Stage développeuse web", "Casablanca", "Forum entreprises", 62);
        offer.ChangeStatus(ApplicationStatus.Interview, DaysAgo(48));
        offer.ChangeStatus(ApplicationStatus.Offer, DaysAgo(4));
        yield return offer;

        var rejected = New("Cap Assurances", "Stage développement Java", "Casablanca", "LinkedIn", 70);
        rejected.ChangeStatus(ApplicationStatus.Rejected, DaysAgo(51));
        yield return rejected;

        var withdrawn = New("Argane Tech", "Stage support applicatif", "Agadir", "Site de l'entreprise", 95);
        withdrawn.ChangeStatus(ApplicationStatus.Withdrawn, DaysAgo(80));
        yield return withdrawn;
    }
}
