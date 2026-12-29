namespace MainMemo.Core.Email;

public interface IEmailSender
{
    Task Send(EmailMessage message, CancellationToken cancellation = default);
}
