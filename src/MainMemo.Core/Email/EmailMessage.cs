namespace MainMemo.Core.Email;

public record EmailMessage(string To, string Subject, string Body, string? MessageId = null);
