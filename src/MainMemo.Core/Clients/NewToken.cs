namespace MainMemo.Core.Clients;

/// <summary>O token em texto aberto só existe nesta resposta (TK-03).</summary>
public record NewToken(ClientSummary Client, string Token);
