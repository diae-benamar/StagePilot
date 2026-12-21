using StagePilot.Core.Applications;

namespace StagePilot.Web.Pages.Applications;

/// <summary>Champs du formulaire, communs à la création et à la modification.</summary>
public sealed class ApplicationForm
{
    public string? Company { get; set; }
    public string? Position { get; set; }
    public string? City { get; set; }
    public string? Source { get; set; }
    public string? OfferUrl { get; set; }
    public string? ContactName { get; set; }
    public string? ContactEmail { get; set; }

    public ApplicationDetails ToDetails() => new()
    {
        Company = Company ?? "",
        Position = Position ?? "",
        City = City,
        Source = Source,
        OfferUrl = OfferUrl,
        ContactName = ContactName,
        ContactEmail = ContactEmail
    };

    public static ApplicationForm From(ApplicationDetails details) => new()
    {
        Company = details.Company,
        Position = details.Position,
        City = details.City,
        Source = details.Source,
        OfferUrl = details.OfferUrl,
        ContactName = details.ContactName,
        ContactEmail = details.ContactEmail
    };
}
