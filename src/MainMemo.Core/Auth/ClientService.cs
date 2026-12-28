using System.Text.Json;
using MainMemo.Core.Data;
using MainMemo.Core.Email;
using MainMemo.Core.Knowledge;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MainMemo.Core.Auth;

public record ClientInfo(long Id, string Name, string Transport, string TokenPrefix, string[] Permissions, string Status, string? BoundClientName, string? BlockedReason, DateTimeOffset? LastUsedAt, DateTimeOffset CreatedAt);
public record NewToken(ClientInfo Client, string Token);

public class ClientService(MemoDb db, ClientRegistry registry, IEmailSender email, TimeProvider time, ILogger<ClientService> logger)
{
    public static readonly TimeSpan LearningWindow = TimeSpan.FromMinutes(10);

    public async Task<List<ClientInfo>> List(Actor actor)
    {
        actor.RequirePanel();
        return (await db.Clients.AsNoTracking().Where(c => c.UserId == actor.UserId).OrderBy(c => c.Id).ToListAsync()).Select(Info).ToList();
    }

    /// <summary>TK-01 a TK-05. O token só aparece no retorno desta chamada.</summary>
    public async Task<NewToken> Create(long userId, string name, string transport = "header", string[]? permissions = null)
    {
        if (transport is not ("header" or "url")) throw DomainException.Validation("O transporte é 'header' ou 'url'.");
        var granted = permissions ?? (transport == "url" ? [Actor.Read, Actor.Write, Actor.Jobs] : Actor.All);
        if (granted.Except(Actor.All).Any()) throw DomainException.Validation($"Permissões válidas: {string.Join(", ", Actor.All)}.");
        if (transport == "url" && granted.Contains(Actor.Delete)) throw DomainException.Validation("Token de URL nunca recebe memory:delete.");
        var token = Token.New();
        var client = new ApiClient { UserId = userId, Name = TextRules.Name(name), Transport = transport, TokenHash = Token.Hash(token), TokenPrefix = token[..8], Permissions = granted, CreatedAt = time.GetUtcNow() };
        db.Clients.Add(client);
        await db.SaveChangesAsync();
        registry.Set(client);
        return new(Info(client), token);
    }

    public async Task<NewToken> Rotate(Actor actor, long id)
    {
        var client = await Own(actor, id);
        var token = Token.New();
        (client.TokenHash, client.TokenPrefix) = (Token.Hash(token), token[..8]);
        Unbind(client);
        await Save(client, "rotated");
        return new(Info(client), token);
    }

    public async Task<ClientInfo> Revoke(Actor actor, long id)
    {
        var client = await Own(actor, id);
        client.Status = "revoked";
        await Save(client, "revoked");
        return Info(client);
    }

    /// <summary>TK-15: "era eu", refaz o vínculo no próximo uso.</summary>
    public async Task<ClientInfo> Unblock(Actor actor, long id)
    {
        var client = await Own(actor, id);
        if (client.Status != "blocked") throw DomainException.Validation("O cliente não está bloqueado.");
        Unbind(client);
        await Save(client, "unblocked");
        return Info(client);
    }

    /// <summary>TK-09 a TK-14. Devolve false quando o sinal diverge e o cliente fica bloqueado.</summary>
    public async Task<bool> Verify(ApiClient client, string? name, string? userAgentFamily)
    {
        var now = time.GetUtcNow();
        var family = string.IsNullOrWhiteSpace(userAgentFamily) ? null : userAgentFamily;
        var learning = client.BoundAt is null || now - client.BoundAt < LearningWindow;
        var mismatch = !learning && (name is not null
            ? client.BoundClientName is not null && client.BoundClientName != name
            : family is not null && client.BoundUaFamilies.Length > 0 && !client.BoundUaFamilies.Contains(family));
        if (mismatch) return await Block(client, name is not null ? $"Nome de cliente diferente: {Clip(name)}" : $"User-Agent diferente: {Clip(family!)}");

        var newName = client.BoundClientName is null && name is not null;
        var newFamily = learning && family is not null && !client.BoundUaFamilies.Contains(family) && client.BoundUaFamilies.Length < 5;
        if (client.BoundAt is not null && !newName && !newFamily) return true;
        var first = client.BoundAt is null;
        client.BoundAt ??= now;
        client.BoundClientName ??= name is null ? null : Clip(name);
        if (newFamily) client.BoundUaFamilies = [.. client.BoundUaFamilies, family!];
        await SaveBinding(client, first ? "bound" : null);
        return true;
    }

    /// <summary>TK-12: bloqueia, registra e avisa uma vez (depois disso a requisição nem chega aqui).</summary>
    private async Task<bool> Block(ApiClient client, string reason)
    {
        lock (client)
        {
            if (client.Status == "blocked") return false;
            (client.Status, client.BlockedReason) = ("blocked", reason);
        }
        await SaveBinding(client, "mismatch_blocked", reason);
        var to = await db.Users.Where(u => u.Id == client.UserId).Select(u => u.Email).FirstAsync();
        try
        {
            await email.Send(new(to, $"Main Memo: cliente \"{client.Name}\" bloqueado",
                $"O token de \"{client.Name}\" foi usado de um jeito diferente do vinculado.\n{reason}\n\nNo painel, em Clientes, escolha \"era eu\" ou \"trocar token\"."));
        }
        catch (Exception e) { logger.LogError(e, "Falha ao enviar o aviso de bloqueio do cliente {Client}", client.Id); }
        return false;
    }

    private static void Unbind(ApiClient client) =>
        (client.Status, client.BoundAt, client.BoundClientName, client.BoundUaFamilies, client.BlockedReason) = ("active", null, null, [], null);

    private async Task<ApiClient> Own(Actor actor, long id)
    {
        actor.RequirePanel();
        return await db.Clients.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id && c.UserId == actor.UserId && c.Status != "revoked") ?? throw DomainException.NotFound();
    }

    /// <summary>Alteração pelo painel: grava e substitui a entrada do cache.</summary>
    private async Task Save(ApiClient client, string eventKind)
    {
        db.Clients.Update(client);
        Event(client.Id, eventKind);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        registry.Set(client);
    }

    /// <summary>
    /// Vínculo feito durante uma requisição. <paramref name="client"/> já é o objeto do cache; o filtro por hash e status
    /// impede que uma requisição em andamento desfaça uma revogação ou troca de token.
    /// </summary>
    private async Task SaveBinding(ApiClient client, string? eventKind, string? reason = null)
    {
        await db.Clients.Where(c => c.Id == client.Id && c.TokenHash == client.TokenHash && c.Status == "active").ExecuteUpdateAsync(s => s
            .SetProperty(c => c.Status, client.Status).SetProperty(c => c.BlockedReason, client.BlockedReason).SetProperty(c => c.BoundAt, client.BoundAt)
            .SetProperty(c => c.BoundClientName, client.BoundClientName).SetProperty(c => c.BoundUaFamilies, client.BoundUaFamilies));
        if (eventKind is null) return;
        Event(client.Id, eventKind, reason);
        await db.SaveChangesAsync();
    }

    private void Event(long clientId, string kind, string? reason = null) =>
        db.SecurityEvents.Add(new SecurityEvent { ClientId = clientId, Kind = kind, Detail = JsonSerializer.Serialize(new { reason }), CreatedAt = time.GetUtcNow() });

    private static string Clip(string text) => text.Length <= 80 ? text : text[..80];

    private static ClientInfo Info(ApiClient c) => new(c.Id, c.Name, c.Transport, c.TokenPrefix, c.Permissions, c.Status, c.BoundClientName, c.BlockedReason, c.LastUsedAt, c.CreatedAt);
}
