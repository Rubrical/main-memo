namespace MainMemo.Core.Jobs;

/// <summary>Um lembrete na lista em memória. A versão detecta alteração ou cancelamento.</summary>
public record PendingReminder(long JobId, DateTimeOffset DueAt, int Version);
