using MainMemo.Core.Data;
using MainMemo.Core.Knowledge;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Teams;

/// <summary>Criar equipes e administrar quem participa.</summary>
public class TeamService(MemoDb db, TeamAccess access, TimeProvider time)
{
    /// <summary>RN-34: quem cria a equipe é admin.</summary>
    public async Task<long> Create(Actor actor, string name)
    {
        actor.RequirePanel();
        var teamName = TextRules.Name(name, "nome da equipe");

        return await db.InTransaction(async () =>
        {
            var now = time.GetUtcNow();
            var team = new Workspace
            {
                Kind = WorkspaceKind.Team,
                Name = teamName,
                CreatedBy = actor.UserId,
                CreatedAt = now,
            };
            db.Workspaces.Add(team);
            await db.SaveChangesAsync();

            db.Members.Add(new WorkspaceMember
            {
                WorkspaceId = team.Id,
                UserId = actor.UserId,
                Role = WorkspaceRole.Admin,
                JoinedAt = now,
            });
            return team.Id;
        });
    }

    public async Task<TeamDetails> Details(Actor actor, long teamId)
    {
        var (team, role) = await access.Find(actor, teamId);
        var invitations = role == WorkspaceRole.Admin ? await PendingInvitations(teamId) : [];

        return new TeamDetails(team.Id, team.Name, role, await Members(teamId), invitations);
    }

    public async Task ChangeRole(Actor actor, long teamId, long userId, string role)
    {
        WorkspaceRoles.Require(role);
        await access.RequireAdmin(actor, teamId);

        await ChangeMembership(teamId, userId, member => member.Role = role, losesAdmin: role != WorkspaceRole.Admin);
    }

    /// <summary>Um admin remove qualquer um; um membro só pode sair. O que a pessoa gravou permanece (RN-36).</summary>
    public async Task Remove(Actor actor, long teamId, long userId)
    {
        if (userId == actor.UserId)
        {
            await access.Find(actor, teamId);
        }
        else
        {
            await access.RequireAdmin(actor, teamId);
        }

        await ChangeMembership(teamId, userId, member => db.Members.Remove(member), losesAdmin: true);
    }

    /// <summary>RN-35: uma equipe nunca fica sem admin. A trava impede duas saídas simultâneas.</summary>
    private Task<bool> ChangeMembership(long teamId, long userId, Action<WorkspaceMember> change, bool losesAdmin) =>
        db.InTransaction(async () =>
        {
            await db.Database.ExecuteSqlAsync($"select pg_advisory_xact_lock({teamId})");

            var member = await db.Members.FirstOrDefaultAsync(m => m.WorkspaceId == teamId && m.UserId == userId)
                ?? throw DomainException.NotFound();

            if (losesAdmin && member.Role == WorkspaceRole.Admin) await RequireAnotherAdmin(teamId, userId);

            change(member);
            return true;
        });

    private async Task RequireAnotherAdmin(long teamId, long userId)
    {
        var another = await db.Members.AnyAsync(m =>
            m.WorkspaceId == teamId && m.UserId != userId && m.Role == WorkspaceRole.Admin);

        if (!another) throw DomainException.Validation("A equipe precisa de um admin. Promova outra pessoa antes.");
    }

    private Task<List<TeamMember>> Members(long teamId)
    {
        var query =
            from member in db.Members
            join user in db.Users on member.UserId equals user.Id
            where member.WorkspaceId == teamId
            orderby member.JoinedAt, user.Id
            select new TeamMember(user.Id, user.DisplayName, user.Email!, member.Role, member.JoinedAt);

        return query.ToListAsync();
    }

    private Task<List<PendingInvite>> PendingInvitations(long teamId)
    {
        var now = time.GetUtcNow();

        return db.Invites
            .Where(i => i.WorkspaceId == teamId && i.AcceptedAt == null && i.RevokedAt == null && i.ExpiresAt > now)
            .OrderBy(i => i.Id)
            .Select(i => new PendingInvite(i.Id, i.Email, i.Role, i.ExpiresAt))
            .ToListAsync();
    }
}
