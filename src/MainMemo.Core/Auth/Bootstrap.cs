using MainMemo.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Core.Auth;

public static class Bootstrap
{
    /// <summary>PN-03: o primeiro usuário e o workspace pessoal vêm de BOOTSTRAP_EMAIL.</summary>
    public static Task<long> EnsureUser(this MemoDb db, string email, TimeProvider time) => db.InTransaction(async () =>
    {
        var lower = email.Trim().ToLowerInvariant();
        if (await db.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == lower) is { } existing) return existing.Id;
        var now = time.GetUtcNow();
        var user = new AppUser { Email = lower, DisplayName = lower.Split('@')[0], CreatedAt = now };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        var workspace = new Workspace { Kind = "personal", Name = "Pessoal", CreatedBy = user.Id, CreatedAt = now };
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync();
        db.Members.Add(new WorkspaceMember { WorkspaceId = workspace.Id, UserId = user.Id, Role = "admin", JoinedAt = now });
        return user.Id;
    });
}
