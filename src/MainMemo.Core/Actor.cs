namespace MainMemo.Core;

/// <summary>Quem está agindo: um cliente MCP (com <see cref="ClientId"/>) ou o painel (sem).</summary>
public record Actor(long UserId, long? ClientId, IReadOnlyCollection<string> Permissions)
{
    public bool IsPanel => ClientId is null;

    public static Actor Panel(long userId) => new(userId, ClientId: null, Core.Permissions.All);

    public void Require(string permission)
    {
        if (Permissions.Contains(permission)) return;

        throw DomainException.Forbidden($"O token não tem a permissão '{permission}'. Avise o usuário.");
    }

    public void RequirePanel()
    {
        if (IsPanel) return;

        throw DomainException.Forbidden("Esta ação só existe no painel.");
    }
}
