using MainMemo.Core.Data;
using MainMemo.Core.Knowledge;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Clients;

/// <summary>Administração dos tokens pelo dono: criar, trocar, revogar e desbloquear.</summary>
public class ClientService(MemoDb db, ClientRegistry registry, SecurityLog log, TimeProvider time)
{
    public async Task<List<ClientSummary>> List(Actor actor)
    {
        actor.RequirePanel();

        var clients = await db.Clients
            .AsNoTracking()
            .Where(client => client.UserId == actor.UserId)
            .OrderBy(client => client.Id)
            .ToListAsync();

        return clients.Select(ClientSummary.From).ToList();
    }

    /// <summary>TK-01 a TK-05.</summary>
    public async Task<NewToken> Create(
        long userId,
        string name,
        string transport = Transport.Header,
        string[]? permissions = null)
    {
        var granted = Grant(transport, permissions);
        var token = ApiToken.New();
        var client = new ApiClient
        {
            UserId = userId,
            Name = TextRules.Name(name),
            Transport = transport,
            TokenHash = ApiToken.Hash(token),
            TokenPrefix = token[..ApiToken.PrefixLength],
            Permissions = granted,
            CreatedAt = time.GetUtcNow(),
        };

        db.Clients.Add(client);
        await db.SaveChangesAsync();
        registry.Set(client);

        return new(ClientSummary.From(client), token);
    }

    public async Task<NewToken> Rotate(Actor actor, long id)
    {
        var client = await FindOwn(actor, id);
        var token = ApiToken.New();

        client.TokenHash = ApiToken.Hash(token);
        client.TokenPrefix = token[..ApiToken.PrefixLength];
        Unbind(client);
        await Save(client, "rotated");

        return new(ClientSummary.From(client), token);
    }

    public async Task<ClientSummary> Revoke(Actor actor, long id)
    {
        var client = await FindOwn(actor, id);
        client.Status = ClientStatus.Revoked;
        await Save(client, "revoked");

        return ClientSummary.From(client);
    }

    /// <summary>TK-15: "era eu", o vínculo é refeito no próximo uso.</summary>
    public async Task<ClientSummary> Unblock(Actor actor, long id)
    {
        var client = await FindOwn(actor, id);
        if (client.Status != ClientStatus.Blocked) throw DomainException.Validation("O cliente não está bloqueado.");

        Unbind(client);
        await Save(client, "unblocked");

        return ClientSummary.From(client);
    }

    private static string[] Grant(string transport, string[]? requested)
    {
        if (transport is not (Transport.Header or Transport.Url))
        {
            throw DomainException.Validation("O transporte é 'header' ou 'url'.");
        }

        var granted = requested ?? DefaultPermissions(transport);

        if (granted.Except(Permissions.All).Any())
        {
            throw DomainException.Validation($"Permissões válidas: {string.Join(", ", Permissions.All)}.");
        }

        if (transport == Transport.Url && granted.Contains(Permissions.Delete))
        {
            throw DomainException.Validation("Token de URL nunca recebe memory:delete.");
        }

        return granted;
    }

    private static string[] DefaultPermissions(string transport) =>
        transport == Transport.Url
            ? [Permissions.Read, Permissions.Write, Permissions.Jobs]
            : Permissions.All;

    private static void Unbind(ApiClient client)
    {
        client.Status = ClientStatus.Active;
        client.BoundAt = null;
        client.BoundClientName = null;
        client.BoundUaFamilies = [];
        client.BlockedReason = null;
    }

    private async Task<ApiClient> FindOwn(Actor actor, long id)
    {
        actor.RequirePanel();

        var client = await db.Clients
            .AsNoTracking()
            .FirstOrDefaultAsync(client =>
                client.Id == id && client.UserId == actor.UserId && client.Status != ClientStatus.Revoked);

        return client ?? throw DomainException.NotFound();
    }

    private async Task Save(ApiClient client, string eventKind)
    {
        db.Clients.Update(client);
        log.Record(client.Id, eventKind);
        await db.SaveChangesAsync();

        db.ChangeTracker.Clear();
        registry.Set(client);
    }
}
