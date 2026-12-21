using StagePilot.Core.Common;

namespace StagePilot.Core.Applications;

/// <summary>Informations saisies par l'utilisateur sur une candidature.</summary>
public sealed record ApplicationDetails
{
    public const int ShortTextLength = 120;
    public const int UrlLength = 500;

    public required string Company { get; init; }
    public required string Position { get; init; }
    public string? City { get; init; }
    public string? Source { get; init; }
    public string? OfferUrl { get; init; }
    public string? ContactName { get; init; }
    public string? ContactEmail { get; init; }

    /// <summary>Retourne une copie nettoyée, ou lève une <see cref="DomainException"/>.</summary>
    public ApplicationDetails Validated()
    {
        var url = Clean(OfferUrl, "Le lien de l'offre", UrlLength);

        // Seuls http et https sont acceptés : un lien « javascript: » serait exécutable au clic.
        if (url is not null &&
            !(Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
              (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)))
        {
            throw new DomainException("Le lien de l'offre doit commencer par http:// ou https://.");
        }

        var email = Clean(ContactEmail, "L'e-mail du contact", ShortTextLength);
        if (email is not null && !EmailAddress.IsValid(email))
        {
            throw new DomainException("L'e-mail du contact n'est pas valide.");
        }

        return this with
        {
            Company = Clean(Company, "L'entreprise", ShortTextLength)
                ?? throw new DomainException("Indiquez le nom de l'entreprise."),
            Position = Clean(Position, "Le poste", ShortTextLength)
                ?? throw new DomainException("Indiquez l'intitulé du poste."),
            City = Clean(City, "La ville", ShortTextLength),
            Source = Clean(Source, "La source", ShortTextLength),
            OfferUrl = url,
            ContactName = Clean(ContactName, "Le nom du contact", ShortTextLength),
            ContactEmail = email
        };
    }

    private static string? Clean(string? value, string field, int maxLength)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        return trimmed.Length <= maxLength
            ? trimmed
            : throw new DomainException($"{field} ne doit pas dépasser {maxLength} caractères.");
    }
}
