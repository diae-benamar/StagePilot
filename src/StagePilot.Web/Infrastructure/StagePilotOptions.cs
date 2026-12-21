namespace StagePilot.Web.Infrastructure;

public sealed class StagePilotOptions
{
    /// <summary>Nombre de jours sans réponse avant de proposer une relance.</summary>
    public int FollowUpAfterDays { get; set; } = 10;

    /// <summary>Fuseau horaire utilisé pour saisir et afficher les dates.</summary>
    public string TimeZone { get; set; } = "Africa/Casablanca";

    /// <summary>Crée au démarrage un compte de démonstration avec des candidatures fictives.</summary>
    public bool DemoAccount { get; set; }

    public TimeSpan FollowUpDelay => TimeSpan.FromDays(FollowUpAfterDays);
}

public static class RateLimits
{
    public const string Accounts = "comptes";
}
