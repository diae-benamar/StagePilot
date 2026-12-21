using System.Text;

namespace StagePilot.Core.Applications;

/// <summary>Export CSV séparé par des points-virgules, le format attendu par Excel en français.</summary>
public static class CsvExporter
{
    private static readonly char[] FormulaStarts = ['=', '+', '-', '@', '\t', '\r'];

    public static string Export(
        IEnumerable<JobApplication> applications,
        Func<ApplicationStatus, string> statusLabel,
        Func<DateTimeOffset, DateTimeOffset> toLocalTime)
    {
        var csv = new StringBuilder();
        AppendRow(csv, "Entreprise", "Poste", "Ville", "Source", "Statut", "Envoyée le", "Entretien le", "Contact", "E-mail", "Lien");

        foreach (var application in applications)
        {
            var details = application.Details;
            AppendRow(csv,
                details.Company, details.Position, details.City, details.Source,
                statusLabel(application.Status),
                application.SentAt is { } sent ? toLocalTime(sent).ToString("yyyy-MM-dd") : null,
                application.InterviewAt is { } interview ? toLocalTime(interview).ToString("yyyy-MM-dd HH:mm") : null,
                details.ContactName, details.ContactEmail, details.OfferUrl);
        }

        return csv.ToString();
    }

    private static void AppendRow(StringBuilder csv, params string?[] values) =>
        csv.AppendJoin(';', values.Select(Escape)).Append("\r\n");

    private static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return "";
        }

        // Un tableur exécute une cellule qui commence par « = » : l'apostrophe la force en texte.
        if (FormulaStarts.Contains(value[0]))
        {
            value = "'" + value;
        }

        return value.IndexOfAny([';', '"', '\n', '\r']) >= 0 ? $"\"{value.Replace("\"", "\"\"")}\"" : value;
    }
}
