using MainMemo.Core.Email;
using Microsoft.Extensions.Logging;

namespace MainMemo.Core.Users;

/// <summary>Os e-mails de conta e de equipe.</summary>
public class AccountEmails(IEmailSender sender, ILogger<AccountEmails> logger)
{
    public Task SendInvitation(string to, string link) => Deliver(to, "Você foi convidado para o Main Memo", $"""
        Para criar sua senha e entrar, abra o link abaixo. Ele vale por 7 dias.

        {link}
        """);

    public Task SendPasswordReset(string to, string link) => Deliver(to, "Redefinição de senha do Main Memo", $"""
        Para escolher uma nova senha, abra o link abaixo. Ele vale por 1 hora.

        {link}

        Se não foi você, ignore este e-mail.
        """);

    public Task SendEmailConfirmation(string to, string link) => Deliver(to, "Confirme seu novo e-mail no Main Memo", $"""
        Para passar a usar este endereço, abra o link abaixo.

        {link}
        """);

    public Task SendEmailChangeNotice(string to, string newEmail) => Deliver(to, "Pedido de troca de e-mail", $"""
        Foi pedido trocar o e-mail da sua conta para {newEmail}.
        Se não foi você, troque sua senha agora.
        """);

    public Task SendTeamInvitation(string to, string team, string link) => Deliver(to, $"Convite para a equipe {team}", $"""
        Você foi convidado para a equipe "{team}". O link vale por 7 dias e só funciona na conta deste e-mail.

        {link}
        """);

    /// <summary>Uma falha de SMTP não desfaz a operação: dá para reenviar ou gerar o link pela linha de comando.</summary>
    private async Task Deliver(string to, string subject, string body)
    {
        try
        {
            await sender.Send(new EmailMessage(to, subject, body));
        }
        catch (Exception error)
        {
            logger.LogError(error, "Falha ao enviar o e-mail \"{Subject}\"", subject);
        }
    }
}
