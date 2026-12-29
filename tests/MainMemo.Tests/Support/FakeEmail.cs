using MainMemo.Core.Email;
using Microsoft.AspNetCore.WebUtilities;

namespace MainMemo.Tests;

public class FakeEmail : IEmailSender
{
    public List<EmailMessage> Sent { get; } = [];
    public int Failures { get; set; }
    public Func<Task>? OnSend { get; set; }

    public async Task Send(EmailMessage message, CancellationToken cancellation = default)
    {
        if (Failures-- > 0)
            throw new InvalidOperationException("SMTP fora do ar");
        if (OnSend is not null)
            await OnSend();

        Sent.Add(message);
    }

    /// <summary>Os parâmetros do link do último e-mail enviado a esse endereço.</summary>
    public Dictionary<string, string> LinkSentTo(string address)
    {
        var body = Sent.Last(message => message.To == address).Body;
        var link = body.Split('\n')
            .Select(line => line.Trim())
            .First(line => line.StartsWith("http"));

        return QueryHelpers
            .ParseQuery(new Uri(link).Query)
            .ToDictionary(p => p.Key, p => p.Value.ToString());
    }
}
