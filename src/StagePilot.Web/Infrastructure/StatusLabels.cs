using StagePilot.Core.Applications;

namespace StagePilot.Web.Infrastructure;

/// <summary>Textes français des statuts : le domaine reste indépendant de la langue d'affichage.</summary>
public static class StatusLabels
{
    public static string Label(this ApplicationStatus status) => status switch
    {
        ApplicationStatus.Draft => "Brouillon",
        ApplicationStatus.Sent => "Envoyée",
        ApplicationStatus.FollowedUp => "Relancée",
        ApplicationStatus.Interview => "Entretien",
        ApplicationStatus.Offer => "Offre reçue",
        ApplicationStatus.Accepted => "Acceptée",
        ApplicationStatus.Rejected => "Refusée",
        ApplicationStatus.Withdrawn => "Abandonnée",
        _ => throw new ArgumentOutOfRangeException(nameof(status))
    };

    /// <summary>Texte du bouton qui fait passer la candidature à ce statut.</summary>
    public static string Action(this ApplicationStatus status) => status switch
    {
        ApplicationStatus.Draft => "Remettre en brouillon",
        ApplicationStatus.Sent => "Marquer comme envoyée",
        ApplicationStatus.FollowedUp => "Noter une relance",
        ApplicationStatus.Interview => "Entretien obtenu",
        ApplicationStatus.Offer => "Offre reçue",
        ApplicationStatus.Accepted => "J'accepte l'offre",
        ApplicationStatus.Rejected => "Candidature refusée",
        ApplicationStatus.Withdrawn => "Abandonner",
        _ => throw new ArgumentOutOfRangeException(nameof(status))
    };

    public static string CssClass(this ApplicationStatus status) => $"stamp stamp-{status.ToString().ToLowerInvariant()}";
}
