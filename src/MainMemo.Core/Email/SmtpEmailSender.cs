using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using MimeKit;

namespace MainMemo.Core.Email;

/// <summary>SMTP com STARTTLS (Gmail na porta 587), configurado pelas variáveis EMAIL_*.</summary>
public class SmtpEmailSender(IConfiguration config) : IEmailSender
{
    private const int TimeoutMilliseconds = 30_000;

    public async Task Send(EmailMessage message, CancellationToken cancellation = default)
    {
        var user = config["EMAIL_USER"]!;
        var password = config["EMAIL_PASSWORD"]!.Replace(" ", ""); // o Gmail mostra a senha de app com espaços

        using var smtp = new SmtpClient { Timeout = TimeoutMilliseconds };
        var port = config.GetValue("EMAIL_PORT", 587);

        await smtp.ConnectAsync(config["EMAIL_HOST"]!, port, SecureSocketOptions.StartTls, cancellation);
        await smtp.AuthenticateAsync(user, password, cancellation);
        await smtp.SendAsync(Compose(message, sender: config["EMAIL_FROM"] is { Length: > 0 } from ? from : user), cancellation);
        await smtp.DisconnectAsync(true, cancellation);
    }

    private static MimeMessage Compose(EmailMessage message, string sender)
    {
        var mail = new MimeMessage
        {
            Subject = message.Subject,
            Body = new TextPart("plain") { Text = message.Body },
        };

        mail.From.Add(new MailboxAddress("Main Memo", sender));
        mail.To.Add(MailboxAddress.Parse(message.To));

        if (message.MessageId is not null)
        {
            mail.MessageId = message.MessageId;
        }

        return mail;
    }
}
