using MainMemo.Core.Data;
using MainMemo.Core.Email;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MainMemo.Core.Clients;

/// <summary>
/// Detecção de token compartilhado (TK-09 a TK-14). Pega descuido, não ataque: os dois sinais são declarados
/// pelo próprio cliente.
/// </summary>
public class ClientBinding(
    MemoDb db,
    SecurityLog log,
    IEmailSender email,
    TimeProvider time,
    ILogger<ClientBinding> logger)
{
    public static readonly TimeSpan LearningWindow = TimeSpan.FromMinutes(10);

    private const int MaxFamilies = 5;
    private const int MaxSignalLength = 80;

    /// <summary>Devolve false quando um sinal diverge do vínculo; o cliente fica bloqueado.</summary>
    /// <param name="client">O objeto que está no cache.</param>
    public async Task<bool> Verify(ApiClient client, string? name, string? userAgentFamily)
    {
        var family = string.IsNullOrWhiteSpace(userAgentFamily) ? null : userAgentFamily;
        var learning = client.BoundAt is null || time.GetUtcNow() - client.BoundAt < LearningWindow;
        var mismatch = learning ? null : Mismatch(client, name, family);

        if (mismatch is null)
        {
            await Learn(client, name, family, learning);
            return true;
        }

        await Block(client, mismatch);
        return false;
    }

    /// <summary>TK-11: com nome, compara o nome; sem nome, a família do User-Agent. Ausência não é divergência.</summary>
    private static string? Mismatch(ApiClient client, string? name, string? family)
    {
        if (name is not null)
        {
            var differs = client.BoundClientName is not null && client.BoundClientName != name;
            return differs ? $"Nome de cliente diferente: {Clip(name)}" : null;
        }

        var unknown = family is not null
            && client.BoundUaFamilies.Length > 0
            && !client.BoundUaFamilies.Contains(family);

        return unknown ? $"User-Agent diferente: {Clip(family!)}" : null;
    }

    /// <summary>TK-09 e TK-10: guarda o nome no primeiro uso e as famílias vistas nos primeiros 10 minutos.</summary>
    private async Task Learn(ApiClient client, string? name, string? family, bool learning)
    {
        var isFirstUse = client.BoundAt is null;
        var newName = client.BoundClientName is null && name is not null;
        var newFamily = learning
            && family is not null
            && !client.BoundUaFamilies.Contains(family)
            && client.BoundUaFamilies.Length < MaxFamilies;

        if (!isFirstUse && !newName && !newFamily) return;

        client.BoundAt ??= time.GetUtcNow();
        client.BoundClientName ??= name is null ? null : Clip(name);

        if (newFamily)
        {
            client.BoundUaFamilies = [.. client.BoundUaFamilies, family!];
        }

        await Persist(client, isFirstUse ? "bound" : null);
    }

    /// <summary>TK-12: bloqueia, registra e avisa uma única vez.</summary>
    private async Task Block(ApiClient client, string reason)
    {
        lock (client)
        {
            if (client.Status == ClientStatus.Blocked) return;

            client.Status = ClientStatus.Blocked;
            client.BlockedReason = reason;
        }

        await Persist(client, "mismatch_blocked", reason);
        await Warn(client, reason);
    }

    /// <summary>O filtro por hash e status impede que uma requisição em andamento desfaça uma revogação.</summary>
    private async Task Persist(ApiClient client, string? eventKind, string? reason = null)
    {
        await db.Clients
            .Where(c => c.Id == client.Id && c.TokenHash == client.TokenHash && c.Status == ClientStatus.Active)
            .ExecuteUpdateAsync(update => update
                .SetProperty(c => c.Status, client.Status)
                .SetProperty(c => c.BlockedReason, client.BlockedReason)
                .SetProperty(c => c.BoundAt, client.BoundAt)
                .SetProperty(c => c.BoundClientName, client.BoundClientName)
                .SetProperty(c => c.BoundUaFamilies, client.BoundUaFamilies));

        if (eventKind is null) return;

        log.Record(client.Id, eventKind, reason);
        await db.SaveChangesAsync();
    }

    private async Task Warn(ApiClient client, string reason)
    {
        var address = await db.Users
            .Where(user => user.Id == client.UserId)
            .Select(user => user.Email)
            .FirstAsync();

        var message = new EmailMessage(
            address!,
            $"Main Memo: cliente \"{client.Name}\" bloqueado",
            $"""
            O token de "{client.Name}" foi usado de um jeito diferente do vinculado.
            {reason}

            No painel, em Clientes, escolha "era eu" ou "trocar token".
            """);

        try
        {
            await email.Send(message);
        }
        catch (Exception error)
        {
            logger.LogError(error, "Falha ao enviar o aviso de bloqueio do cliente {Client}", client.Id);
        }
    }

    private static string Clip(string text) => text.Length <= MaxSignalLength ? text : text[..MaxSignalLength];
}
