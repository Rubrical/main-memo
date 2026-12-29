using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MainMemo.Core.Email;

/// <summary>Usado sem EMAIL_HOST. Só em desenvolvimento o corpo, que pode ter um link de acesso, vai para o log.</summary>
public class LogEmailSender(IHostEnvironment environment, ILogger<LogEmailSender> logger) : IEmailSender
{
    public Task Send(EmailMessage message, CancellationToken cancellation = default)
    {
        var body = environment.IsDevelopment() ? message.Body : "(omitido)";
        logger.LogWarning("E-mail não configurado. Assunto: {Subject}\n{Body}", message.Subject, body);

        return Task.CompletedTask;
    }
}
