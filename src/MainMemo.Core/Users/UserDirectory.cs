using MainMemo.Core.Data;
using Microsoft.AspNetCore.Identity;

namespace MainMemo.Core.Users;

/// <summary>Cria e localiza usuários.</summary>
public class UserDirectory(MemoDb db, UserManager<AppUser> users, TimeProvider time)
{
    public Task<AppUser?> FindByEmail(string email) => users.FindByEmailAsync(email.Trim());

    public async Task<AppUser> Get(long userId) =>
        await users.FindByIdAsync(userId.ToString()) ?? throw DomainException.NotFound();

    /// <summary>Cria a conta ainda sem senha, junto com o workspace pessoal.</summary>
    public Task<AppUser> Create(string email, bool isAdmin)
    {
        var address = email.Trim().ToLowerInvariant();

        return db.InTransaction(async () =>
        {
            var user = new AppUser
            {
                UserName = address,
                Email = address,
                DisplayName = address.Split('@')[0],
                IsAdmin = isAdmin,
                CreatedAt = time.GetUtcNow(),
            };
            await users.CreateAsync(user).OrThrow();

            await CreatePersonalWorkspace(user.Id);
            return user;
        });
    }

    private async Task CreatePersonalWorkspace(long userId)
    {
        var now = time.GetUtcNow();
        var workspace = new Workspace
        {
            Kind = WorkspaceKind.Personal,
            Name = "Pessoal",
            CreatedBy = userId,
            CreatedAt = now,
        };
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync();

        db.Members.Add(new WorkspaceMember
        {
            WorkspaceId = workspace.Id,
            UserId = userId,
            Role = WorkspaceRole.Admin,
            JoinedAt = now,
        });
    }
}
