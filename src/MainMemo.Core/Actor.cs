namespace MainMemo.Core;

/// <summary>Quem está agindo: um cliente MCP (ClientId) ou o painel (ClientId nulo).</summary>
public record Actor(long UserId, long? ClientId, IReadOnlyCollection<string> Permissions)
{
    public const string Read = "memory:read", Write = "memory:write", Delete = "memory:delete", Jobs = "jobs";
    public static readonly string[] All = [Read, Write, Delete, Jobs];
    public bool IsPanel => ClientId is null;
    public static Actor Panel(long userId) => new(userId, null, All);

    public void Require(string permission)
    {
        if (!Permissions.Contains(permission)) throw DomainException.Forbidden($"O token não tem a permissão '{permission}'. Avise o usuário.");
    }

    public void RequirePanel()
    {
        if (!IsPanel) throw DomainException.Forbidden("Esta ação só existe no painel.");
    }
}
