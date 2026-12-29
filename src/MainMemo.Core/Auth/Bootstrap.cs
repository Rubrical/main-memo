using MainMemo.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Auth;

public static class Bootstrap
{
    /// <summary>PN-03: o primeiro usuário e o workspace pessoal vêm de BOOTSTRAP_EMAIL.</summary>
    public static Task<long> EnsureUser(this MemoDb db, string email, TimeProvider time) =>
        db.InTransaction(async () =>
        {
            var address = email.Trim().ToLowerInvariant();

            var existing = await db.Users.FirstOrDefaultAsync(user => user.Email.ToLower() == address);
            if (existing is not null) return existing.Id;

            var now = time.GetUtcNow();
            var user = new AppUser { Email = address, DisplayName = address.Split('@')[0], CreatedAt = now };
            db.Users.Add(user);
            await db.SaveChangesAsync();

            var workspace = new Workspace
            {
                Kind = WorkspaceKind.Personal,
                Name = "Pessoal",
                CreatedBy = user.Id,
                CreatedAt = now,
            };
            db.Workspaces.Add(workspace);
            await db.SaveChangesAsync();

            db.Members.Add(new WorkspaceMember
            {
                WorkspaceId = workspace.Id,
                UserId = user.Id,
                Role = WorkspaceRole.Admin,
                JoinedAt = now,
            });
            return user.Id;
        });
}
