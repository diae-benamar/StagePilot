using System.Net.Mail;

namespace StagePilot.Core.Common;

public static class EmailAddress
{
    public static bool IsValid(string value) =>
        MailAddress.TryCreate(value, out var address)
        && address.Address == value
        && address.Host.Contains('.');

    public static string Normalize(string value) => value.Trim().ToLowerInvariant();
}
