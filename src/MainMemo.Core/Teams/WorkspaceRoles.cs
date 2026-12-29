using MainMemo.Core.Data;

namespace MainMemo.Core.Teams;

public static class WorkspaceRoles
{
    public static void Require(string role)
    {
        if (role is WorkspaceRole.Admin or WorkspaceRole.Member) return;

        throw DomainException.Validation("O papel é 'admin' ou 'member'.");
    }
}
