using MainMemo.Core.Clients;
using MainMemo.Core.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Users;

/// <summary>Administração de usuários, só para administradores do sistema.</summary>
public class UserAdminService(
    MemoDb db,
    UserManager<AppUser> users,
    UserDirectory directory,
    InvitationService invitations,
    ClientRegistry registry,
    TimeProvider time)
{
    public async Task<List<UserSummary>> List(Actor actor)
    {
        await RequireSystemAdmin(actor);
        var all = await db.Users.AsNoTracking().OrderBy(user => user.Id).ToListAsync();

        return all.Select(UserSummary.From).ToList();
    }

    public async Task<UserSummary> Invite(Actor actor, string email, bool isAdmin)
    {
        await RequireSystemAdmin(actor);

        return UserSummary.From(await invitations.Invite(email, isAdmin));
    }

    public async Task ResendInvitation(Actor actor, long userId)
    {
        await RequireSystemAdmin(actor);
        await invitations.Resend(userId);
    }

    /// <summary>Derruba as sessões e os tokens na hora. As memórias permanecem.</summary>
    public async Task<UserSummary> Disable(Actor actor, long userId)
    {
        await RequireSystemAdmin(actor);
        if (userId == actor.UserId) throw DomainException.Validation("Você não pode desativar a própria conta.");

        var user = await directory.Get(userId);
        user.DisabledAt = time.GetUtcNow();
        await users.UpdateSecurityStampAsync(user).OrThrow();
        registry.RemoveUser(userId);

        return UserSummary.From(user);
    }

    public async Task<UserSummary> Enable(Actor actor, long userId)
    {
        await RequireSystemAdmin(actor);

        var user = await directory.Get(userId);
        user.DisabledAt = null;
        await users.UpdateAsync(user).OrThrow();
        await registry.Load(db);

        return UserSummary.From(user);
    }

    public async Task<UserSummary> SetAdmin(Actor actor, long userId, bool isAdmin)
    {
        await RequireSystemAdmin(actor);

        var user = await directory.Get(userId);
        if (!isAdmin) await RequireAnotherAdmin(userId);

        user.IsAdmin = isAdmin;
        await users.UpdateAsync(user).OrThrow();

        return UserSummary.From(user);
    }

    private async Task RequireSystemAdmin(Actor actor)
    {
        actor.RequirePanel();

        var isAdmin = await db.Users.AnyAsync(u => u.Id == actor.UserId && u.IsAdmin && u.DisabledAt == null);
        if (isAdmin) return;

        throw DomainException.Forbidden("Só um administrador do sistema pode fazer isso.");
    }

    private async Task RequireAnotherAdmin(long userId)
    {
        var another = await db.Users.AnyAsync(u =>
            u.Id != userId && u.IsAdmin && u.DisabledAt == null && u.EmailConfirmed);

        if (!another) throw DomainException.Validation("O sistema precisa de pelo menos um administrador ativo.");
    }
}
