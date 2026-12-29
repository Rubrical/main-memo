using MainMemo.Core.Data;
using MainMemo.Core.Knowledge;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Teams;

/// <summary>Regras de quem pode administrar uma equipe.</summary>
public class TeamAccess(MemoDb db, WorkspaceAccess access)
{
    public async Task<(Workspace Team, string Role)> Find(Actor actor, long teamId)
    {
        actor.RequirePanel();
        var role = await access.RoleIn(actor, teamId);

        var team = await db.Workspaces.FirstOrDefaultAsync(w => w.Id == teamId && w.Kind == WorkspaceKind.Team);

        return (team ?? throw DomainException.NotFound(), role);
    }

    public async Task<Workspace> RequireAdmin(Actor actor, long teamId)
    {
        var (team, _) = await Find(actor, teamId);
        await access.RequireAdmin(actor, teamId);

        return team;
    }
}
