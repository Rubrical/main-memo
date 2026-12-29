using System.Net.Mail;

namespace MainMemo.Core.Users;

public static class EmailAddress
{
    public static string Require(string? value)
    {
        var address = (value ?? "").Trim().ToLowerInvariant();
        if (MailAddress.TryCreate(address, out var parsed) && parsed.Address == address) return address;

        throw DomainException.Validation("Informe um e-mail válido.");
    }
}
