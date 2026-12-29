using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using MainMemo.Core.Data;
using MainMemo.Core.Users;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Teams;

/// <summary>RN-33: só se entra por convite, válido por 7 dias, de uso único e vinculado ao e-mail.</summary>
public class TeamInvitationService(
    MemoDb db,
    TeamAccess access,
    Links links,
    AccountEmails emails,
    TimeProvider time)
{
    private static readonly TimeSpan Validity = TimeSpan.FromDays(7);

    public async Task Invite(Actor actor, long teamId, string email, string role)
    {
        WorkspaceRoles.Require(role);
        var team = await access.RequireAdmin(actor, teamId);
        var address = EmailAddress.Require(email);
        var token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

        db.Invites.Add(new WorkspaceInvite
        {
            WorkspaceId = teamId,
            Email = address,
            Role = role,
            TokenHash = Hash(token),
            InvitedBy = actor.UserId,
            ExpiresAt = time.GetUtcNow() + Validity,
        });
        await db.SaveChangesAsync();

        await emails.SendTeamInvitation(address, team.Name, links.TeamInvitation(token));
    }

    public async Task Revoke(Actor actor, long teamId, long invitationId)
    {
        await access.RequireAdmin(actor, teamId);
        var now = time.GetUtcNow();

        var revoked = await db.Invites
            .Where(i => i.Id == invitationId && i.WorkspaceId == teamId && i.AcceptedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(i => i.RevokedAt, now));

        if (revoked == 0) throw DomainException.NotFound();
    }

    /// <summary>Devolve o id da equipe em que a pessoa entrou.</summary>
    public async Task<long> Accept(Actor actor, string token)
    {
        actor.RequirePanel();
        var hash = Hash(token ?? "");

        return await db.InTransaction(async () =>
        {
            var invite = await FindUsable(actor, hash);
            invite.AcceptedAt = time.GetUtcNow();

            var alreadyMember = await db.Members.AnyAsync(m =>
                m.WorkspaceId == invite.WorkspaceId && m.UserId == actor.UserId);

            if (!alreadyMember)
            {
                db.Members.Add(new WorkspaceMember
                {
                    WorkspaceId = invite.WorkspaceId,
                    UserId = actor.UserId,
                    Role = invite.Role,
                    JoinedAt = time.GetUtcNow(),
                });
            }

            return invite.WorkspaceId;
        });
    }

    /// <summary>A linha fica travada, para o convite não ser usado duas vezes ao mesmo tempo.</summary>
    private async Task<WorkspaceInvite> FindUsable(Actor actor, byte[] hash)
    {
        var rows = await db.Invites
            .FromSql($"select * from workspace_invite where token_hash = {hash} for update")
            .ToListAsync();
        var email = await db.Users.Where(u => u.Id == actor.UserId).Select(u => u.Email!).FirstAsync();

        var invite = rows.FirstOrDefault(i =>
            i.AcceptedAt == null
            && i.RevokedAt == null
            && i.ExpiresAt > time.GetUtcNow()
            && string.Equals(i.Email, email, StringComparison.OrdinalIgnoreCase));

        return invite ?? throw DomainException.Validation(
            "O convite é inválido, já foi usado, expirou ou é de outro e-mail.");
    }

    private static byte[] Hash(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));
}
