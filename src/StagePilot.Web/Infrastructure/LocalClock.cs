using Microsoft.Extensions.Options;

namespace StagePilot.Web.Infrastructure;

/// <summary>Convertit entre l'heure enregistrée (UTC) et l'heure locale affichée.</summary>
public sealed class LocalClock(TimeProvider time, IOptions<StagePilotOptions> options)
{
    public TimeZoneInfo Zone { get; } = TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZone);

    public DateTimeOffset UtcNow => time.GetUtcNow();

    public DateOnly Today => DateOnly.FromDateTime(ToLocal(UtcNow).DateTime);

    public DateTimeOffset ToLocal(DateTimeOffset date) => TimeZoneInfo.ConvertTime(date, Zone);

    /// <summary>Interprète une date saisie dans un formulaire comme une heure locale.</summary>
    public DateTimeOffset FromInput(DateTime input)
    {
        var local = DateTime.SpecifyKind(input, DateTimeKind.Unspecified);
        return new DateTimeOffset(local, Zone.GetUtcOffset(local)).ToUniversalTime();
    }

    public string Day(DateTimeOffset date) => ToLocal(date).ToString("d MMMM yyyy");

    public string DayAndTime(DateTimeOffset date) => ToLocal(date).ToString("dddd d MMMM 'à' HH:mm");

    /// <summary>« aujourd'hui », « hier » ou « il y a 12 jours ».</summary>
    public string Ago(DateTimeOffset date) => DaysSince(date) switch
    {
        <= 0 => "aujourd'hui",
        1 => "hier",
        var days => $"il y a {days} jours"
    };

    private int DaysSince(DateTimeOffset date) =>
        Today.DayNumber - DateOnly.FromDateTime(ToLocal(date).DateTime).DayNumber;
}
