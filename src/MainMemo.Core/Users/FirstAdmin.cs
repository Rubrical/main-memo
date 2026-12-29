using MainMemo.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Users;

/// <summary>O primeiro administrador vem de BOOTSTRAP_EMAIL e recebe o convite por e-mail.</summary>
public class FirstAdmin(MemoDb db, UserDirectory directory, InvitationService invitations)
{
    public async Task Ensure(string email)
    {
        if (await db.Users.AnyAsync(user => user.IsAdmin)) return;

        var existing = await directory.FindByEmail(email);
        if (existing is null)
        {
            await invitations.Invite(email, isAdmin: true);
            return;
        }

        existing.IsAdmin = true;
        await db.SaveChangesAsync();
    }
}
