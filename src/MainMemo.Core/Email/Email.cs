using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;

namespace MainMemo.Core.Email;

public record EmailMessage(string To, string Subject, string Body, string? MessageId = null);

public interface IEmailSender
{
    Task Send(EmailMessage message, CancellationToken cancellation = default);
}

/// <summary>SMTP com STARTTLS (Gmail na porta 587), configurado por EMAIL_*.</summary>
public class SmtpEmailSender(IConfiguration config) : IEmailSender
{
    public async Task Send(EmailMessage message, CancellationToken cancellation = default)
    {
        var user = config["EMAIL_USER"]!;
        var mail = new MimeMessage { Subject = message.Subject, Body = new TextPart("plain") { Text = message.Body } };
        mail.From.Add(new MailboxAddress("Main Memo", config["EMAIL_FROM"] is { Length: > 0 } from ? from : user));
        mail.To.Add(MailboxAddress.Parse(message.To));
        if (message.MessageId is not null) mail.MessageId = message.MessageId;
        using var smtp = new SmtpClient { Timeout = 30_000 };
        await smtp.ConnectAsync(config["EMAIL_HOST"]!, config.GetValue("EMAIL_PORT", 587), SecureSocketOptions.StartTls, cancellation);
        await smtp.AuthenticateAsync(user, config["EMAIL_PASSWORD"]!.Replace(" ", ""), cancellation);
        await smtp.SendAsync(mail, cancellation);
        await smtp.DisconnectAsync(true, cancellation);
    }
}

/// <summary>Sem EMAIL_HOST, só registra o assunto no log.</summary>
public class LogEmailSender(ILogger<LogEmailSender> logger) : IEmailSender
{
    public Task Send(EmailMessage message, CancellationToken cancellation = default)
    {
        logger.LogWarning("E-mail não configurado. Assunto não enviado: {Subject}", message.Subject);
        return Task.CompletedTask;
    }
}
